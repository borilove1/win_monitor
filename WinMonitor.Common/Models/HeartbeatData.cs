using System;
using WinMonitor.Common.Enums;

namespace WinMonitor.Common.Models
{
    public class HeartbeatData
    {
        public string AgentId { get; set; }
        public string AgentName { get; set; }
        public string BranchId { get; set; }
        public string BranchName { get; set; }
        public string SubstationId { get; set; }
        public string SubstationName { get; set; }
        public AgentStatus Status { get; set; }
        public DateTime Timestamp { get; set; }
        public SystemResourceInfo Resources { get; set; }
        public TargetStatusInfo[] MonitorTargets { get; set; }
        public ProcessResourceInfo[] Processes { get; set; }
        public ServiceInfo[] Services { get; set; }
        public RecoveryChainStatus ActiveRecovery { get; set; }
    }

    public class TargetStatusInfo
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public MonitorTargetType Type { get; set; }
        public TargetStatus Status { get; set; }
    }
}
