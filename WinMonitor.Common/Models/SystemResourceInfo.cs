namespace WinMonitor.Common.Models
{
    public class SystemResourceInfo
    {
        public double CpuPercent { get; set; }
        public double MemoryPercent { get; set; }
        public double MemoryUsedGB { get; set; }
        public double MemoryTotalGB { get; set; }
        public DiskInfo[] Disks { get; set; }
    }

    public class DiskInfo
    {
        public string DriveLetter { get; set; }
        public double UsedGB { get; set; }
        public double TotalGB { get; set; }
        public double Percent { get; set; }
    }

    public class ProcessResourceInfo
    {
        public string Name { get; set; }
        public int Pid { get; set; }
        public double CpuPercent { get; set; }
        public double MemoryMB { get; set; }
        public bool Responding { get; set; }
    }

    public class ServiceInfo
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string Status { get; set; }
        public string StartType { get; set; }
    }
}
