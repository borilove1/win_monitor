using System;
using WinMonitor.Common.Enums;

namespace WinMonitor.Common.Models
{
    public class WorkerStatus
    {
        public AgentStatus Status { get; set; }
        public DateTime LastSent { get; set; }
        public double CpuPercent { get; set; }
        public double MemoryPercent { get; set; }
        public double MemoryUsedGB { get; set; }
        public double MemoryTotalGB { get; set; }
        public DiskStatusInfo[] Disks { get; set; }
        public TargetStatusEntry[] MonitorTargets { get; set; }
        public bool ServerConnected { get; set; }
        public string AgentId { get; set; }
        public string AgentName { get; set; }
        public string ServerUrl { get; set; }
    }

    public class DiskStatusInfo
    {
        public string DriveLetter { get; set; }
        public double UsedGB { get; set; }
        public double TotalGB { get; set; }
        public double Percent { get; set; }
    }

    public class TargetStatusEntry
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Type { get; set; }
        public string Status { get; set; }
    }
}
