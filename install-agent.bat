@echo off
echo ========================================
echo  WinMonitor Agent Service 설치
echo ========================================
echo.

REM 관리자 권한 확인
net session >nul 2>&1
if %ERRORLEVEL% NEQ 0 (
    echo [오류] 관리자 권한으로 실행해주세요!
    echo        이 파일을 우클릭 → "관리자 권한으로 실행"
    pause
    exit /b 1
)

REM 서비스 등록
echo [1/3] 서비스 등록 중...
sc create WinMonitorAgent ^
    binPath= "%~dp0WinMonitor.AgentService.exe" ^
    start= auto ^
    DisplayName= "WinMonitor Agent"

if %ERRORLEVEL% NEQ 0 (
    echo [경고] 서비스가 이미 등록되어 있거나 등록 실패
)

REM 서비스 설명 설정
echo [2/3] 서비스 설정 중...
sc description WinMonitorAgent "WinMonitor Agent - Windows 데몬 감시 및 자동 복구 서비스"

REM 실패 시 자동 재시작 설정 (60초 후, 하루 최대 3회)
echo [3/3] 실패 복구 정책 설정 중...
sc failure WinMonitorAgent reset= 86400 actions= restart/60000/restart/60000/restart/60000

echo.
echo ========================================
echo  설치 완료!
echo ========================================
echo.
echo  다음 단계:
echo    1. WinMonitor.AgentTray.exe --setup 으로 설정 (아직 안 했다면)
echo    2. net start WinMonitorAgent 으로 서비스 시작
echo    3. (선택) WinMonitor.AgentTray.exe 를 시작 프로그램에 등록
echo.
pause
