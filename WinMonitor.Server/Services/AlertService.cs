using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.Server.Services
{
    public class AlertService
    {
        private readonly ILogger<AlertService> _logger;

        public AlertService(ILogger<AlertService> logger)
        {
            _logger = logger;
        }

        public void ProcessHeartbeat(HeartbeatData heartbeat)
        {
            // 장애 감지 로깅
            if (heartbeat.Status == AgentStatus.Danger)
            {
                _logger.LogWarning("[장애] Agent: {AgentId} ({AgentName}) - 장애 감지",
                    heartbeat.AgentId, heartbeat.AgentName);
            }

            // RecoveryChain 진행 상황 로깅
            if (heartbeat.ActiveRecovery != null && heartbeat.ActiveRecovery.IsRunning)
            {
                _logger.LogInformation(
                    "[복구진행] Agent: {AgentId} - Step {Current}/{Total}",
                    heartbeat.AgentId,
                    heartbeat.ActiveRecovery.CurrentStepOrder,
                    heartbeat.ActiveRecovery.TotalSteps);
            }

            // 감시 대상 상태 체크
            if (heartbeat.MonitorTargets != null)
            {
                foreach (var target in heartbeat.MonitorTargets)
                {
                    if (target.Status != TargetStatus.Running)
                    {
                        _logger.LogWarning("[대상이상] Agent: {AgentId}, Target: {Target}, Status: {Status}",
                            heartbeat.AgentId, target.Name, target.Status);
                    }
                }
            }
        }
    }
}
