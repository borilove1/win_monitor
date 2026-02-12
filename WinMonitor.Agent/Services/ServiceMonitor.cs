using System;
using System.Linq;
using System.Management;
using System.ServiceProcess;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.Agent.Services
{
    public class ServiceMonitor
    {
        public TargetStatus CheckService(string serviceName)
        {
            try
            {
                using (var sc = new ServiceController(serviceName))
                {
                    switch (sc.Status)
                    {
                        case ServiceControllerStatus.Running:
                            return TargetStatus.Running;
                        case ServiceControllerStatus.Stopped:
                            return TargetStatus.Stopped;
                        default:
                            return TargetStatus.NotResponding;
                    }
                }
            }
            catch (InvalidOperationException)
            {
                return TargetStatus.NotFound;
            }
        }

        public ServiceInfo[] GetMonitoredServices(MonitorTarget[] targets)
        {
            if (targets == null) return new ServiceInfo[0];

            var serviceTargets = targets
                .Where(t => t.Type == MonitorTargetType.Service)
                .ToArray();

            var result = new System.Collections.Generic.List<ServiceInfo>();

            foreach (var target in serviceTargets)
            {
                try
                {
                    using (var sc = new ServiceController(target.Name))
                    {
                        result.Add(new ServiceInfo
                        {
                            Name = sc.ServiceName,
                            DisplayName = sc.DisplayName,
                            Status = sc.Status.ToString(),
                            StartType = GetStartType(sc.ServiceName)
                        });
                    }
                }
                catch
                {
                    result.Add(new ServiceInfo
                    {
                        Name = target.Name,
                        DisplayName = target.DisplayName ?? target.Name,
                        Status = "NotFound",
                        StartType = "Unknown"
                    });
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// WMI로 서비스 시작 유형 조회 (.NET 4.5에서는 ServiceController.StartType 없음)
        /// </summary>
        private string GetStartType(string serviceName)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT StartMode FROM Win32_Service WHERE Name='" + serviceName.Replace("'", "''") + "'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return (obj["StartMode"] ?? "Unknown").ToString();
                    }
                }
            }
            catch { }
            return "Unknown";
        }
    }
}
