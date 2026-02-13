using System.ComponentModel;
using System.Configuration.Install;
using System.ServiceProcess;

namespace WinMonitor.AgentService
{
    [RunInstaller(true)]
    public class ProjectInstaller : Installer
    {
        public ProjectInstaller()
        {
            var serviceProcessInstaller = new ServiceProcessInstaller
            {
                Account = ServiceAccount.LocalSystem
            };

            var serviceInstaller = new ServiceInstaller
            {
                ServiceName = "WinMonitorAgent",
                DisplayName = "WinMonitor Agent",
                Description = "WinMonitor Agent - Windows 데몬 감시 및 자동 복구 서비스",
                StartType = ServiceStartMode.Automatic
            };

            serviceInstaller.AfterInstall += (s, e) =>
            {
                // 서비스 실패 시 자동 재시작 설정 (60초 후, 하루 3회)
                System.Diagnostics.Process.Start("sc.exe",
                    "failure WinMonitorAgent reset= 86400 actions= restart/60000/restart/60000/restart/60000");
            };

            Installers.Add(serviceProcessInstaller);
            Installers.Add(serviceInstaller);
        }
    }
}
