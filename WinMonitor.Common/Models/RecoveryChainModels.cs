using System;
using WinMonitor.Common.Enums;

namespace WinMonitor.Common.Models
{
    /// <summary>
    /// 종속성 기반 단계적 자동 복구 설정
    /// 특허 핵심 기능: 서비스 간 종속 관계를 정의하여 순차적으로 복구하고
    /// 각 단계마다 헬스체크를 수행하여 안전한 복구를 보장
    /// </summary>
    public class RecoveryChainConfig
    {
        public bool Enabled { get; set; }
        public RecoveryStep[] Steps { get; set; }
        public int MaxRetryPerStep { get; set; } = 2;
        public string OnAllFailed { get; set; } = "StopAndAlert";
    }

    public class RecoveryStep
    {
        public int Order { get; set; }
        public string Target { get; set; }
        public string Type { get; set; }
        public string Action { get; set; }
        public string BatPath { get; set; }
        public HealthCheckConfig HealthCheck { get; set; }
    }

    public class HealthCheckConfig
    {
        public string Type { get; set; }
        public int Port { get; set; }
        public string Url { get; set; }
        public int ExpectedStatus { get; set; } = 200;
        public int TimeoutSeconds { get; set; } = 30;
    }

    /// <summary>
    /// 복구 체인 진행 상태 (Agent → Server 실시간 보고용)
    /// </summary>
    public class RecoveryChainStatus
    {
        public bool IsRunning { get; set; }
        public DateTime? StartedAt { get; set; }
        public int CurrentStepOrder { get; set; }
        public int TotalSteps { get; set; }
        public RecoveryStepProgress[] StepResults { get; set; }
    }

    public class RecoveryStepProgress
    {
        public int Order { get; set; }
        public string Target { get; set; }
        public string Action { get; set; }
        public RecoveryStepStatus Status { get; set; }
        public int RetryCount { get; set; }
        public string Message { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
