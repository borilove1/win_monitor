using Microsoft.Extensions.Hosting;

namespace WinMonitor.Server.Services
{
    public class TimeoutChecker : BackgroundService
    {
        private readonly AgentTracker _tracker;
        private readonly ILogger<TimeoutChecker> _logger;
        private const int CheckIntervalSeconds = 15;
        private const int TimeoutSeconds = 90; // Heartbeat 3회 누락 시 오프라인

        public TimeoutChecker(AgentTracker tracker, ILogger<TimeoutChecker> logger)
        {
            _tracker = tracker;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(CheckIntervalSeconds * 1000, stoppingToken);

                foreach (var agent in _tracker.GetAllAgents())
                {
                    if (agent.Status != Common.Enums.AgentStatus.Offline)
                    {
                        var elapsed = DateTime.Now - agent.LastHeartbeat;
                        if (elapsed.TotalSeconds > TimeoutSeconds)
                        {
                            _logger.LogWarning("[타임아웃] Agent: {AgentId} - {Seconds}초 무응답 → 오프라인",
                                agent.AgentId, (int)elapsed.TotalSeconds);
                            _tracker.MarkOffline(agent.AgentId);
                        }
                    }
                }
            }
        }
    }
}
