namespace WinMonitor.Common.Enums
{
    public enum AgentStatus
    {
        Normal,
        Warning,
        Danger,
        Offline
    }

    public enum MonitorTargetType
    {
        Service,
        Process
    }

    public enum TargetStatus
    {
        Running,
        Stopped,
        NotResponding,
        NotFound
    }
}
