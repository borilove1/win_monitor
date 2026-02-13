# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# WinMonitor - Windows 원격 데몬 감시 및 복구 시스템

## 프로젝트 개요

원격 Windows 서버/PC에서 실행 중인 서비스와 프로세스를 중앙에서 감시하고,
장애 감지 시 **종속성 기반 단계적 자동 복구**(RecoveryChain)를 수행하는 시스템.
CPU/메모리/디스크 시스템 자원 모니터링 포함, 웹 대시보드로 실시간 확인 가능.

- **용도**: 전력회사 변전소 서버 원격 감시 (폐쇄망 환경)
- **관리 단위**: 직할/전력지사(Branch) → 변전소(Substation) → 서버(Agent) 3단계 계층
- **감시 대상**: Windows 서비스 + 일반 프로세스 + 시스템 자원

## 아키텍처

```
  [브라우저]
      │ (웹 대시보드 - Vue.js SPA + SignalR)
      ▼
[Monitor Server :30100]  ←── HTTPS ──→  [Agent PC 1]
  - ASP.NET 8 Minimal API                (감시 대상)
  - SignalR (실시간 푸시)  ←── HTTPS ──→  [Agent PC 2]
  - LiteDB (감사 로그)                    (감시 대상)
  - JWT 인증 (대시보드)    ←── HTTPS ──→  [Agent PC N]
```

### 통신 흐름

| 방향 | 프로토콜 | 설명 |
|------|----------|------|
| Agent → Server | HTTP POST `/api/heartbeat` (30초 간격) | 서비스/프로세스 상태 + 시스템 자원 |
| Agent → Server | HTTP GET `/api/commands/{agentId}` (10초 간격) | 대기 명령 폴링 |
| Server → 브라우저 | SignalR WebSocket `/hubs/monitor` | 실시간 상태 푸시 ("AgentUpdated") |
| 브라우저 → Server | REST API (JWT Bearer) | 명령 전송 (서비스 재시작, bat 실행, 리부팅) |

## 기술 스택

| 프로젝트 | 프레임워크 | 비고 |
|----------|-----------|------|
| WinMonitor.Common | .NET Standard 2.0 | 공유 모델/열거형, 의존성 없음 |
| WinMonitor.Agent | .NET Framework 4.6.2 (WinForms) | 시스템 트레이 앱, NuGet: Newtonsoft.Json |
| WinMonitor.Server | .NET 8.0 (ASP.NET Core) | NuGet: LiteDB, SignalR, System.IdentityModel.Tokens.Jwt |
| 웹 대시보드 | Vue.js 3 (no-build) + SignalR JS | 로컬 JS 파일 (폐쇄망), 빌드 불필요 |

## 프로젝트 구조

```
WinMonitor/
├── WinMonitor.sln
├── .gitignore
├── build-agent.bat              # Agent 프로덕션 빌드 (SHA256 체크섬 생성)
├── build-server.bat             # Server 프로덕션 빌드 (SingleFile+ReadyToRun+체크섬)
│
├── WinMonitor.Common/           # 공유 라이브러리 (.NET Standard 2.0)
│   ├── Enums/
│   │   ├── ServiceStatus.cs     # AgentStatus, MonitorTargetType, TargetStatus
│   │   └── CommandType.cs       # CommandType, CommandStatus, HealthCheckType, RecoveryStepStatus, RecoveryFailurePolicy
│   └── Models/
│       ├── MonitorTarget.cs     # 감시 대상 정의 (Type, Name, DisplayName, RecoveryBatPath)
│       ├── SystemResourceInfo.cs # CPU/메모리/디스크 + ProcessResourceInfo, ServiceInfo, DiskInfo
│       ├── HeartbeatData.cs     # Agent→Server 상태 보고 (TargetStatusInfo 포함)
│       ├── AgentCommand.cs      # Server→Agent 명령 (CommandId, Type, Target, BatPath)
│       └── RecoveryChainModels.cs # 단계적 복구 설정/상태 (RecoveryChainConfig, RecoveryStep, HealthCheckConfig, RecoveryChainStatus)
│
├── WinMonitor.Agent/            # 대상 PC에 설치 (.NET Framework 4.6.2 WinForms)
│   ├── Program.cs               # 엔트리포인트: TLS 설정, IntegrityCheck, 설정로드, TrayApp 실행
│   ├── AgentConfig.cs           # 에이전트 설정 구조체 (서버URL, API Key, 감시대상, 복구체인 등)
│   ├── TrayApp.cs               # NotifyIcon 시스템 트레이 (상태 색상, 우클릭 메뉴, Worker 통합)
│   ├── Worker.cs                # 메인 엔진: heartbeat/명령폴링 타이머, 상태 판정, 복구 트리거
│   ├── Logger.cs                # 파일 로거 (logs/YYYY-MM-DD.log, thread-safe)
│   ├── Forms/
│   │   └── SetupForm.cs         # 초기 설정 GUI (3탭: 기본정보/감시대상/복구체인)
│   ├── Services/
│   │   ├── ProcessMonitor.cs    # 프로세스 감시 (PerformanceCounter "Working Set - Private")
│   │   ├── ServiceMonitor.cs    # 서비스 감시 (ServiceController)
│   │   ├── SystemResourceCollector.cs # 시스템 자원 수집 (GlobalMemoryStatusEx P/Invoke, WMI CPU)
│   │   ├── HeartbeatSender.cs   # POST /api/heartbeat (X-Api-Key, X-Agent-Id 헤더)
│   │   ├── CommandPoller.cs     # GET /api/commands/{agentId}
│   │   ├── CommandExecutor.cs   # 명령 실행 (화이트리스트 검증 후 RestartService/KillAndRestart/RunBat/Reboot)
│   │   ├── RecoveryChainExecutor.cs # 종속성 기반 단계적 복구 (헬스체크: TCP/HTTP/ProcessResponding)
│   │   └── IntegrityChecker.cs  # SHA256 실행파일 위변조 검증
│   └── appsettings.json         # 에이전트 설정 템플릿
│
└── WinMonitor.Server/           # 관리 서버 (.NET 8 ASP.NET Core)
    ├── Program.cs               # 서버 시작: HTTPS :30100, 미들웨어, 엔드포인트 매핑
    ├── Auth/
    │   ├── SecurityConfig.cs    # 보안 설정 모델 (AllowedAgents, Users, JwtSecret)
    │   ├── ApiKeyMiddleware.cs  # 이중 인증: JWT(대시보드) + API Key+IP(Agent)
    │   └── JwtHelper.cs         # JWT 발급/검증, SHA256 패스워드 해싱
    ├── Endpoints/
    │   ├── AuthEndpoint.cs      # POST /api/auth/login, GET /api/auth/me
    │   ├── HeartbeatEndpoint.cs # POST /api/heartbeat, GET /api/agents, GET /api/agents/{id}
    │   └── CommandEndpoint.cs   # POST /api/commands, GET /api/commands/{agentId}
    ├── Hubs/
    │   └── MonitorHub.cs        # SignalR Hub (/hubs/monitor) — "AgentUpdated" 브로드캐스트
    ├── Services/
    │   ├── AgentTracker.cs      # ConcurrentDictionary 기반 에이전트 상태 추적 + SignalR 브로드캐스트
    │   ├── CommandQueue.cs      # ConcurrentQueue 기반 에이전트별 명령 큐
    │   ├── AlertService.cs      # 장애 감지 로깅 (Danger 상태, 비정상 타겟)
    │   ├── AuditLogService.cs   # LiteDB 감사 로그 (data/winmonitor.db)
    │   ├── TimeoutChecker.cs    # BackgroundService — 90초 heartbeat 미수신 시 Offline 판정
    │   └── IntegrityChecker.cs  # SHA256 실행파일 위변조 검증
    ├── wwwroot/
    │   ├── index.html           # 메인 대시보드 (Vue.js SPA, 사이드바 트리, 게이지, 테이블)
    │   ├── login.html           # 로그인 페이지 (JWT 토큰 → localStorage)
    │   ├── css/style.css        # 다크 테마 CSS (CSS Variables, 반응형)
    │   ├── js/dashboard.js      # Vue 앱 (SignalR 클라이언트, 명령 전송, 이벤트 로그)
    │   └── lib/
    │       ├── vue.global.prod.js   # Vue.js 3 (로컬 파일)
    │       └── signalr.min.js       # SignalR JS 클라이언트 (로컬 파일)
    └── appsettings.json         # 서버 설정 (Security 섹션: AllowedAgents, Users, JWT)
```

## 핵심 로직

### Worker.cs — 에이전트 메인 루프

```
[30초마다 OnHeartbeatTick]
  1. SystemResourceCollector.Collect() → CPU/메모리/디스크
  2. ProcessMonitor/ServiceMonitor → 감시 대상 상태 수집
  3. DetermineStatus() → Normal/Warning/Danger 판정
     - Danger: 감시 대상 중 Running/NotFound 아닌 것이 있을 때
     - Warning: CPU/메모리/디스크 임계값 초과
     - Normal: 기본
  4. Danger면 RecoveryChainExecutor 트리거 (백그라운드 스레드)
  5. HeartbeatSender.Send() → 서버로 전체 상태 전송
  6. StatusChanged 이벤트 → 트레이 아이콘 색상 변경

[10초마다 OnCommandPollTick]
  1. CommandPoller.Poll() → 서버에서 대기 명령 수신
  2. CommandExecutor.Execute() → 화이트리스트 검증 후 실행
```

### RecoveryChainExecutor — 종속성 기반 단계적 복구 (특허 핵심)

```
ExecuteChain():
  1. 실패한 타겟만 필터링
  2. Steps를 Order 순서로 순차 실행:
     for each step (Order 순):
       - 해당 타겟이 실패 상태가 아니면 스킵
       - 액션 실행 (RestartService / KillAndRestart / RunBat)
       - 헬스체크 수행 (TcpPort / HttpGet / ProcessResponding)
       - 성공 → 다음 스텝으로
       - 실패 → MaxRetryPerStep까지 재시도
       - 전체 실패 → OnAllFailed 정책 적용 (StopAndAlert / ForceReboot / ContinueNext)
  3. 진행 상황을 RecoveryChainStatus에 기록 → heartbeat로 서버에 실시간 보고
```

### 메모리 측정 (작업 관리자 동일값)

- **시스템 메모리**: `GlobalMemoryStatusEx` Win32 API (P/Invoke) — `dwMemoryLoad`가 작업 관리자 %와 동일
- **프로세스 메모리**: `PerformanceCounter("Process", "Working Set - Private")` — 작업 관리자 "메모리" 열과 동일
  - 동일 이름 프로세스가 여러 개일 때 `processName#1`, `#2` 인스턴스를 PID로 매칭
  - 폴백: `Process.WorkingSet64` (공유 DLL 포함이라 작업 관리자보다 높게 나옴)
- **CPU**: WMI `Win32_Processor.LoadPercentage` (전체 코어 평균)

## API 엔드포인트

| Method | Path | 인증 | 설명 |
|--------|------|------|------|
| POST | `/api/auth/login` | 없음 | 로그인 → JWT 발급 |
| GET | `/api/auth/me` | JWT | 현재 사용자 정보 |
| POST | `/api/heartbeat` | API Key | Agent 상태 보고 |
| GET | `/api/agents` | 없음(개발) | 전체 에이전트 목록 |
| GET | `/api/agents/{id}` | 없음(개발) | 특정 에이전트 상태 |
| POST | `/api/commands` | JWT | 명령 전송 (대시보드→Agent) |
| GET | `/api/commands/{agentId}` | API Key | 대기 명령 조회 (Agent 폴링) |
| GET | `/api/logs` | 없음(개발) | 최근 감사 로그 |
| GET | `/api/logs/{agentId}` | 없음(개발) | 에이전트별 감사 로그 |

## 보안

### 인증 계층 (ApiKeyMiddleware)

```
요청 → 정적파일/SignalR? → 통과
     → /api/auth/*? → 통과 (로그인)
     → Authorization: Bearer JWT? → JwtHelper.ValidateToken() → 대시보드 요청
     → X-Api-Key 헤더? → AllowedAgents 목록 검증 + IP 화이트리스트 → Agent 요청
     → GET /api/agents 또는 /api/logs? → 통과 (조회용)
     → 그 외 → 403 Forbidden (JSON 응답)
```

### 보안 기능 목록

| 기능 | 구현 위치 | 설명 |
|------|-----------|------|
| HTTPS 통신 | Server Program.cs | 자체 서명 인증서, :30100 |
| 인증서 피닝 | Agent HeartbeatSender.cs | ServerCertThumbprint로 서버 인증서 검증 |
| API Key + IP 화이트리스트 | Server ApiKeyMiddleware.cs | AllowedAgents 목록 (AgentId+Key+IP) |
| JWT 인증 | Server JwtHelper.cs | HS256, Role/BranchScope 클레임 |
| RBAC | Server SecurityConfig.cs | Admin(전체) / BranchUser(소속 지사만) |
| 명령 화이트리스트 | Agent CommandExecutor.cs | AllowedServices, AllowedBatPaths 검증 |
| 실행파일 무결성 검증 | Agent/Server IntegrityChecker.cs | SHA256 체크섬 비교 |
| 감사 로그 | Server AuditLogService.cs | LiteDB에 모든 요청/차단 기록 |
| 개발 모드 | ApiKeyMiddleware.cs | AllowedAgents가 샘플만이면 검증 스킵 |

## 대시보드 (웹 UI)

### 페이지 구조

- **login.html**: 로그인 페이지 → JWT 토큰을 localStorage에 저장
- **index.html**: 메인 대시보드 (SPA)
  - 좌측 사이드바: 지사→변전소→서버 3단계 트리 (상태 아이콘 색상)
  - 메인 화면: 뷰 전환 (home/branch/substation/server)

### 대시보드 뷰

| 뷰 | 내용 |
|---|------|
| home | 전체 현황 요약 카드 + 지사별 상태 카드 + 최근 이벤트 로그 |
| branch | 소속 변전소 카드 목록 (서버별 CPU/MEM 표시) |
| substation | 소속 서버 카드 (CPU/MEM/DISK 원형 게이지) |
| server | 상세: 자원 대형 게이지 + 복구 진행 상태 + 프로세스 테이블 + 서비스 테이블 + 명령 패널 + 이벤트 이력 |

### 실시간 업데이트

- SignalR 연결 시: `connection.on('AgentUpdated', ...)` 수신
- SignalR 미연결 시: 5초마다 `/api/agents` 폴링 폴백
- 이벤트 로그: 30초마다 자동 갱신

## 빌드 및 배포

### 개발 (디버그)

```bash
# 서버 실행
dotnet run --project WinMonitor.Server

# 에이전트 빌드 & 실행
dotnet build WinMonitor.Agent
WinMonitor.Agent\bin\Debug\net462\WinMonitor.Agent.exe
```

### 프로덕션

```bash
# 서버 빌드 (Single-File + ReadyToRun, 소스코드 보호)
build-server.bat
# 결과: dist\server\WinMonitor.Server.exe (~114MB) + checksum.txt

# 에이전트 빌드
build-agent.bat
# 결과: dist\agent\ 폴더 + checksum.txt
```

- **Server**: Self-Contained Single-File + ReadyToRun → .NET 런타임 설치 불필요
- **Agent**: .NET Framework 4.6.2 타겟 → Windows 10/Server 2016 이상에 기본 포함 (런타임 설치 불필요)
- **디버그 심볼 제거**: `-p:DebugType=none -p:DebugSymbols=false`
- **무결성 검증**: 시작 시 `checksum.txt`와 SHA256 비교, 불일치 시 실행 차단

## 설정 파일

### Agent appsettings.json

```json
{
  "AgentConfig": {
    "AgentId": "HQ-D-AA-SCADA-01",
    "AgentName": "SCADA 서버",
    "BranchId": "HQ-DIRECT",
    "BranchName": "직할",
    "SubstationId": "SS-AA",
    "SubstationName": "AA변전소",
    "ServerUrl": "https://192.168.1.100:30100",
    "ApiKey": "shared-secret-key",
    "ServerCertThumbprint": "",
    "HeartbeatIntervalSeconds": 30,
    "MonitorTargets": [
      { "Type": 0, "Name": "MySQL80", "DisplayName": "MySQL 서비스", "RecoveryBatPath": "C:\\scripts\\restart_mysql.bat" },
      { "Type": 1, "Name": "nginx", "DisplayName": "Nginx", "RecoveryBatPath": "" }
    ],
    "ResourceMonitoring": { "Enabled": true, "CpuWarningPercent": 90, "MemoryWarningPercent": 85, "DiskWarningPercent": 90 },
    "AllowedCommands": { "AllowReboot": true, "AllowedServices": ["MySQL80"], "AllowedBatPaths": ["C:\\scripts\\restart_mysql.bat"] },
    "RecoveryChain": {
      "Enabled": true,
      "Steps": [
        { "Order": 1, "Target": "MySQL80", "Type": "Service", "Action": "RestartService",
          "HealthCheck": { "Type": "TcpPort", "Port": 3306, "TimeoutSeconds": 30 } },
        { "Order": 2, "Target": "ScadaHMI", "Type": "Process", "Action": "KillAndRestart",
          "HealthCheck": { "Type": "ProcessResponding", "TimeoutSeconds": 15 } }
      ],
      "MaxRetryPerStep": 2,
      "OnAllFailed": "StopAndAlert"
    }
  }
}
```

### Server appsettings.json — Security 섹션

```json
{
  "Security": {
    "AllowedAgents": [
      { "AgentId": "HQ-D-AA-SCADA-01", "ApiKey": "shared-secret-key", "AllowedIp": "192.168.1.10" }
    ],
    "DashboardAllowedIps": ["192.168.1.50"],
    "JwtSecret": "minimum-32-character-secret-key-here!!",
    "JwtExpirationHours": 12,
    "Users": [
      { "Username": "admin", "PasswordHash": "", "Role": "Admin", "BranchScope": "*" },
      { "Username": "branch1_user", "PasswordHash": "", "Role": "BranchUser", "BranchScope": "BRANCH-01" }
    ]
  }
}
```

> **초기 비밀번호**: PasswordHash가 빈 문자열이면 username == password로 로그인 가능

## 열거형 참조

```
AgentStatus:        0=Normal, 1=Warning, 2=Danger, 3=Offline
MonitorTargetType:  0=Service, 1=Process
TargetStatus:       0=Running, 1=Stopped, 2=NotResponding, 3=NotFound
CommandType:        0=RestartService, 1=KillAndRestart, 2=RunBat, 3=Reboot, 4=StartRecoveryChain
HealthCheckType:    0=TcpPort, 1=HttpGet, 2=ProcessResponding
RecoveryFailurePolicy: 0=StopAndAlert, 1=ForceReboot, 2=ContinueNext
```

## 데이터 저장

| 항목 | 저장소 | 위치 |
|------|--------|------|
| 에이전트 상태 | 인메모리 ConcurrentDictionary | Server AgentTracker.cs |
| 명령 큐 | 인메모리 ConcurrentQueue | Server CommandQueue.cs |
| 감사 로그 | LiteDB | Server data/winmonitor.db |
| 에이전트 설정 | JSON 파일 | Agent appsettings.json |
| 에이전트 로그 | 텍스트 파일 | Agent logs/YYYY-MM-DD.log |

## 코딩 규칙

- **에러 처리**: 감시/수집 로직에서는 빈 catch로 계속 진행 (서비스 가용성 우선)
- **로깅**: Agent는 `Logger.Log()`, Server는 `ILogger<T>`
- **한국어 주석**: 주요 로직에 한국어 설명 포함
- **네이밍**: C# 표준 (PascalCase 클래스/메서드, camelCase 변수)
- **JSON 직렬화**: Agent는 Newtonsoft.Json, Server는 System.Text.Json
- **비동기**: Server는 async/await, Agent는 동기 + Timer 기반
