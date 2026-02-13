using System;
using System.Diagnostics;
using System.Net;
using System.ServiceProcess;
using WinMonitor.AgentService.Services;
using WinMonitor.Common.Enums;

namespace WinMonitor.AgentService
{
    public class AgentWindowsService : ServiceBase
    {
        private Worker _worker;
        private StatusPipeServer _pipeServer;

        public AgentWindowsService()
        {
            ServiceName = "WinMonitorAgent";
            CanStop = true;
            CanShutdown = true;
            CanPauseAndContinue = false;
            AutoLog = true;
        }

        protected override void OnStart(string[] args)
        {
            try
            {
                // TLS 1.2 활성화
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                // 실행 파일 무결성 검사
                if (!IntegrityChecker.Verify())
                {
                    Logger.Log("CRITICAL: 무결성 검사 실패. 서비스 시작 거부.");
                    EventLog.WriteEntry("무결성 검사 실패 - 파일 변조 가능성 감지",
                        EventLogEntryType.Error);
                    ExitCode = 1;
                    Stop();
                    return;
                }

                // 설정 로드
                var config = ConfigHelper.LoadConfig();
                if (config == null || !config.IsConfigured())
                {
                    Logger.Log("CRITICAL: 에이전트 미설정. WinMonitor.AgentTray.exe --setup 을 먼저 실행하세요.");
                    EventLog.WriteEntry("에이전트 미설정. 설정 유틸리티를 먼저 실행하세요.",
                        EventLogEntryType.Error);
                    ExitCode = 1;
                    Stop();
                    return;
                }

                // 워커 시작
                _worker = new Worker(config);
                _worker.StatusChanged += OnWorkerStatusChanged;
                _worker.Start();

                // Named Pipe 서버 시작 (트레이 앱 IPC)
                _pipeServer = new StatusPipeServer(_worker);
                _pipeServer.Start();

                Logger.Log("WinMonitor Agent 서비스 시작 완료.");
            }
            catch (Exception ex)
            {
                Logger.Log("서비스 OnStart 실패: " + ex.ToString());
                EventLog.WriteEntry("OnStart 실패: " + ex.Message,
                    EventLogEntryType.Error);
                ExitCode = 1;
                Stop();
            }
        }

        protected override void OnStop()
        {
            Logger.Log("WinMonitor Agent 서비스 중지 중...");
            try
            {
                _pipeServer?.Stop();
                _worker?.Stop();
            }
            catch (Exception ex)
            {
                Logger.Log("서비스 OnStop 오류: " + ex.Message);
            }
            Logger.Log("WinMonitor Agent 서비스 중지 완료.");
        }

        protected override void OnShutdown()
        {
            // OS 종료 시 호출
            Logger.Log("OS 종료 감지, 서비스 중지 중...");
            OnStop();
            base.OnShutdown();
        }

        private void OnWorkerStatusChanged(object sender, AgentStatus status)
        {
            Logger.Log("상태 변경: " + status.ToString());
        }
    }
}
