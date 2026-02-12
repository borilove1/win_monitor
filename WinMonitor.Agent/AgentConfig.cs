using WinMonitor.Common.Models;

namespace WinMonitor.Agent
{
    public class AgentConfig
    {
        public string AgentId { get; set; }
        public string AgentName { get; set; }
        public string BranchId { get; set; }
        public string BranchName { get; set; }
        public string SubstationId { get; set; }
        public string SubstationName { get; set; }
        public string ServerUrl { get; set; }
        public string ApiKey { get; set; }
        public string ServerCertThumbprint { get; set; }
        public int HeartbeatIntervalSeconds { get; set; } = 30;
        public MonitorTarget[] MonitorTargets { get; set; }
        public ResourceMonitoringConfig ResourceMonitoring { get; set; }
        public AllowedCommandsConfig AllowedCommands { get; set; }
        public RecoveryChainConfig RecoveryChain { get; set; }

        public bool IsConfigured()
        {
            return !string.IsNullOrEmpty(AgentId)
                && !string.IsNullOrEmpty(ServerUrl)
                && !string.IsNullOrEmpty(ApiKey);
        }
    }

    public class ResourceMonitoringConfig
    {
        public bool Enabled { get; set; } = true;
        public int CpuWarningPercent { get; set; } = 90;
        public int MemoryWarningPercent { get; set; } = 85;
        public int DiskWarningPercent { get; set; } = 90;
    }

    public class AllowedCommandsConfig
    {
        public bool AllowReboot { get; set; }
        public string[] AllowedServices { get; set; }
        public string[] AllowedBatPaths { get; set; }
    }

    public class AgentConfigRoot
    {
        public AgentConfig AgentConfig { get; set; }
    }
}
