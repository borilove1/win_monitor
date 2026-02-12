namespace WinMonitor.Common.Enums
{
    public enum CommandType
    {
        RestartService,
        KillAndRestart,
        RunBat,
        Reboot,
        StartRecoveryChain
    }

    public enum CommandStatus
    {
        Pending,
        InProgress,
        Completed,
        Failed
    }

    public enum HealthCheckType
    {
        TcpPort,
        HttpGet,
        ProcessResponding
    }

    public enum RecoveryStepStatus
    {
        Pending,
        InProgress,
        HealthChecking,
        Success,
        Failed,
        Skipped
    }

    public enum RecoveryFailurePolicy
    {
        StopAndAlert,
        ForceReboot,
        ContinueNext
    }
}
