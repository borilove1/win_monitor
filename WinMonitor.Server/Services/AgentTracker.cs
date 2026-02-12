using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;
using WinMonitor.Server.Hubs;

namespace WinMonitor.Server.Services
{
    public class AgentTracker
    {
        private readonly ConcurrentDictionary<string, AgentState> _agents = new();
        private readonly IHubContext<MonitorHub> _hubContext;

        public AgentTracker(IHubContext<MonitorHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task UpdateAgent(HeartbeatData heartbeat)
        {
            var state = _agents.GetOrAdd(heartbeat.AgentId, _ => new AgentState());

            state.AgentId = heartbeat.AgentId;
            state.AgentName = heartbeat.AgentName;
            state.BranchId = heartbeat.BranchId;
            state.BranchName = heartbeat.BranchName;
            state.SubstationId = heartbeat.SubstationId;
            state.SubstationName = heartbeat.SubstationName;
            state.Status = heartbeat.Status;
            state.LastHeartbeat = DateTime.Now;
            state.Resources = heartbeat.Resources;
            state.MonitorTargets = heartbeat.MonitorTargets;
            state.Processes = heartbeat.Processes;
            state.Services = heartbeat.Services;
            state.ActiveRecovery = heartbeat.ActiveRecovery;

            // SignalR로 실시간 브로드캐스트
            await _hubContext.Clients.All.SendAsync("AgentUpdated", state);
        }

        public IEnumerable<AgentState> GetAllAgents()
        {
            return _agents.Values.ToList();
        }

        public AgentState? GetAgent(string agentId)
        {
            _agents.TryGetValue(agentId, out var state);
            return state;
        }

        public void MarkOffline(string agentId)
        {
            if (_agents.TryGetValue(agentId, out var state))
            {
                state.Status = AgentStatus.Offline;
                _hubContext.Clients.All.SendAsync("AgentUpdated", state);
            }
        }
    }

    public class AgentState
    {
        public string AgentId { get; set; } = "";
        public string AgentName { get; set; } = "";
        public string BranchId { get; set; } = "";
        public string BranchName { get; set; } = "";
        public string SubstationId { get; set; } = "";
        public string SubstationName { get; set; } = "";
        public AgentStatus Status { get; set; }
        public DateTime LastHeartbeat { get; set; }
        public SystemResourceInfo? Resources { get; set; }
        public TargetStatusInfo[]? MonitorTargets { get; set; }
        public ProcessResourceInfo[]? Processes { get; set; }
        public ServiceInfo[]? Services { get; set; }
        public RecoveryChainStatus? ActiveRecovery { get; set; }
    }
}
