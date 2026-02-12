using WinMonitor.Common.Enums;

namespace WinMonitor.Common.Models
{
    public class MonitorTarget
    {
        public MonitorTargetType Type { get; set; }
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string RecoveryBatPath { get; set; }
    }
}
