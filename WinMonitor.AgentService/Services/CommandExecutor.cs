using System;
using System.Diagnostics;
using System.Linq;
using System.ServiceProcess;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService.Services
{
    public class CommandExecutor
    {
        private AgentConfig _config;

        public CommandExecutor(AgentConfig config)
        {
            _config = config;
        }

        public void UpdateConfig(AgentConfig config)
        {
            _config = config;
        }

        public void Execute(AgentCommand cmd)
        {
            Logger.Log(string.Format("명령 실행: {0} / 대상: {1}", cmd.Type, cmd.Target));

            // 화이트리스트 검증
            if (!IsAllowed(cmd))
            {
                Logger.Log("명령 거부 (화이트리스트 미등록): " + cmd.Type + " " + cmd.Target);
                return;
            }

            try
            {
                switch (cmd.Type)
                {
                    case CommandType.RestartService:
                        RestartService(cmd.Target);
                        break;
                    case CommandType.KillAndRestart:
                        KillAndRestart(cmd.Target);
                        break;
                    case CommandType.RunBat:
                        RunBat(cmd.BatPath);
                        break;
                    case CommandType.Reboot:
                        RebootPC();
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("명령 실행 실패: " + ex.Message);
            }
        }

        private bool IsAllowed(AgentCommand cmd)
        {
            if (_config.AllowedCommands == null) return false;

            switch (cmd.Type)
            {
                case CommandType.Reboot:
                    return _config.AllowedCommands.AllowReboot;

                case CommandType.RestartService:
                case CommandType.KillAndRestart:
                    if (_config.AllowedCommands.AllowedServices == null) return false;
                    return _config.AllowedCommands.AllowedServices
                        .Any(s => string.Equals(s, cmd.Target, StringComparison.OrdinalIgnoreCase));

                case CommandType.RunBat:
                    if (_config.AllowedCommands.AllowedBatPaths == null) return false;
                    return _config.AllowedCommands.AllowedBatPaths
                        .Any(p => string.Equals(p, cmd.BatPath, StringComparison.OrdinalIgnoreCase));

                default:
                    return false;
            }
        }

        public void RestartService(string serviceName)
        {
            Logger.Log("서비스 재시작: " + serviceName);
            using (var sc = new ServiceController(serviceName))
            {
                if (sc.Status == ServiceControllerStatus.Running)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
                }
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
            }
            Logger.Log("서비스 재시작 완료: " + serviceName);
        }

        public void KillAndRestart(string processName)
        {
            Logger.Log("프로세스 Kill & Restart: " + processName);
            var procs = Process.GetProcessesByName(processName);
            foreach (var p in procs)
            {
                try { p.Kill(); } catch { }
                finally { p.Dispose(); }
            }
        }

        public void RunBat(string batPath)
        {
            Logger.Log("BAT 실행: " + batPath);
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + batPath + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var proc = Process.Start(psi))
            {
                proc.WaitForExit(60000);
                Logger.Log("BAT 종료 코드: " + proc.ExitCode);
            }
        }

        public void RebootPC()
        {
            Logger.Log("PC 재부팅 실행");
            Process.Start("shutdown", "/r /t 5 /c \"WinMonitor 자동 재부팅\"");
        }
    }
}
