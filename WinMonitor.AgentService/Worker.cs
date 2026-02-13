using System;
using System.Linq;
using System.Threading;
using WinMonitor.AgentService.Services;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService
{
    public class Worker
    {
        private AgentConfig _config;
        private Timer _heartbeatTimer;
        private Timer _resourceTimer;
        private Timer _commandPollTimer;
        private readonly ProcessMonitor _processMonitor;
        private readonly ServiceMonitor _serviceMonitor;
        private readonly SystemResourceCollector _resourceCollector;
        private readonly HeartbeatSender _heartbeatSender;
        private readonly CommandPoller _commandPoller;
        private readonly CommandExecutor _commandExecutor;
        private readonly RecoveryChainExecutor _recoveryChainExecutor;

        private AgentStatus _currentStatus = AgentStatus.Normal;
        private DateTime _lastSent;
        private double _cpuPercent;
        private double _memoryPercent;
        private double _memoryUsedGB;
        private double _memoryTotalGB;
        private DiskInfo[] _lastDisks;
        private TargetStatusInfo[] _lastTargets;
        private bool _serverConnected;

        public event EventHandler<AgentStatus> StatusChanged;

        public Worker(AgentConfig config)
        {
            _config = config;
            _processMonitor = new ProcessMonitor();
            _serviceMonitor = new ServiceMonitor();
            _resourceCollector = new SystemResourceCollector();
            _heartbeatSender = new HeartbeatSender(config);
            _commandPoller = new CommandPoller(config);
            _commandExecutor = new CommandExecutor(config);
            _recoveryChainExecutor = new RecoveryChainExecutor(config);
        }

        public void Start()
        {
            // 리소스 수집: 3초 간격 (UI 표시용, 가벼운 작업)
            _resourceTimer = new Timer(OnResourceTick, null, 0, 3000);

            // Heartbeat 전송: 설정 간격 (서버 전송, 무거운 작업)
            var interval = _config.HeartbeatIntervalSeconds * 1000;
            _heartbeatTimer = new Timer(OnHeartbeatTick, null, 2000, interval);
            _commandPollTimer = new Timer(OnCommandPollTick, null, 5000, 10000);
        }

        public void Stop()
        {
            _resourceTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            _resourceTimer?.Dispose();
            _resourceTimer = null;

            _heartbeatTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            _heartbeatTimer?.Dispose();
            _heartbeatTimer = null;

            _commandPollTimer?.Change(Timeout.Infinite, Timeout.Infinite);
            _commandPollTimer?.Dispose();
            _commandPollTimer = null;
        }

        public void UpdateConfig(AgentConfig config)
        {
            _config = config;
            _heartbeatSender.UpdateConfig(config);
            _commandPoller.UpdateConfig(config);
            _commandExecutor.UpdateConfig(config);
            _recoveryChainExecutor.UpdateConfig(config);
        }

        public WorkerStatus GetCurrentStatus()
        {
            var status = new WorkerStatus
            {
                Status = _currentStatus,
                LastSent = _lastSent,
                CpuPercent = _cpuPercent,
                MemoryPercent = _memoryPercent,
                MemoryUsedGB = _memoryUsedGB,
                MemoryTotalGB = _memoryTotalGB,
                ServerConnected = _serverConnected,
                AgentId = _config.AgentId,
                AgentName = _config.AgentName,
                ServerUrl = _config.ServerUrl
            };

            if (_lastDisks != null)
            {
                status.Disks = _lastDisks.Select(d => new DiskStatusInfo
                {
                    DriveLetter = d.DriveLetter,
                    UsedGB = d.UsedGB,
                    TotalGB = d.TotalGB,
                    Percent = d.Percent
                }).ToArray();
            }

            if (_lastTargets != null)
            {
                status.MonitorTargets = _lastTargets.Select(t => new TargetStatusEntry
                {
                    Name = t.Name,
                    DisplayName = t.DisplayName,
                    Type = t.Type.ToString(),
                    Status = t.Status.ToString()
                }).ToArray();
            }

            return status;
        }

        private SystemResourceInfo _lastResources;

        /// <summary>
        /// 3초 간격 리소스 수집 (UI 표시용, 가벼운 작업)
        /// </summary>
        private void OnResourceTick(object state)
        {
            try
            {
                var resources = _resourceCollector.Collect();
                _cpuPercent = resources.CpuPercent;
                _memoryPercent = resources.MemoryPercent;
                _memoryUsedGB = resources.MemoryUsedGB;
                _memoryTotalGB = resources.MemoryTotalGB;
                _lastDisks = resources.Disks;
                _lastResources = resources;

                var targets = CollectTargetStatus();
                _lastTargets = targets;
            }
            catch (Exception ex)
            {
                Logger.Log("Resource collection error: " + ex.Message);
            }
        }

        /// <summary>
        /// Heartbeat 전송 (서버 전송, 설정 간격)
        /// </summary>
        private void OnHeartbeatTick(object state)
        {
            try
            {
                var resources = _lastResources ?? _resourceCollector.Collect();
                var targets = _lastTargets ?? CollectTargetStatus();

                // 프로세스/서비스 상세 정보
                var processes = _processMonitor.GetMonitoredProcesses(_config.MonitorTargets);
                var services = _serviceMonitor.GetMonitoredServices(_config.MonitorTargets);

                // 상태 판정
                var newStatus = DetermineStatus(resources, targets);
                if (newStatus != _currentStatus)
                {
                    _currentStatus = newStatus;
                    StatusChanged?.Invoke(this, _currentStatus);
                }

                // 장애 감지 시 RecoveryChain 실행
                if (_currentStatus == AgentStatus.Danger
                    && _config.RecoveryChain != null
                    && _config.RecoveryChain.Enabled
                    && !_recoveryChainExecutor.IsRunning)
                {
                    _recoveryChainExecutor.ExecuteAsync(targets);
                }

                // Heartbeat 전송
                var heartbeat = new HeartbeatData
                {
                    AgentId = _config.AgentId,
                    AgentName = _config.AgentName,
                    BranchId = _config.BranchId,
                    BranchName = _config.BranchName,
                    SubstationId = _config.SubstationId,
                    SubstationName = _config.SubstationName,
                    Status = _currentStatus,
                    Timestamp = DateTime.Now,
                    Resources = resources,
                    MonitorTargets = targets,
                    Processes = processes,
                    Services = services,
                    ActiveRecovery = _recoveryChainExecutor.GetStatus()
                };

                var success = _heartbeatSender.Send(heartbeat);
                _serverConnected = success;
                if (success)
                {
                    _lastSent = DateTime.Now;
                }
                else if (_currentStatus != AgentStatus.Danger)
                {
                    _currentStatus = AgentStatus.Offline;
                    StatusChanged?.Invoke(this, _currentStatus);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Heartbeat error: " + ex.Message);
            }
        }

        private void OnCommandPollTick(object state)
        {
            try
            {
                var commands = _commandPoller.Poll();
                if (commands == null) return;

                foreach (var cmd in commands)
                {
                    if (cmd.Type == CommandType.StartRecoveryChain)
                    {
                        var targets = CollectTargetStatus();
                        _recoveryChainExecutor.ExecuteAsync(targets);
                    }
                    else
                    {
                        _commandExecutor.Execute(cmd);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Command poll error: " + ex.Message);
            }
        }

        private TargetStatusInfo[] CollectTargetStatus()
        {
            if (_config.MonitorTargets == null) return new TargetStatusInfo[0];

            return _config.MonitorTargets.Select(t =>
            {
                TargetStatus status;
                if (t.Type == MonitorTargetType.Process)
                    status = _processMonitor.CheckProcess(t.Name);
                else
                    status = _serviceMonitor.CheckService(t.Name);

                return new TargetStatusInfo
                {
                    Name = t.Name,
                    DisplayName = t.DisplayName,
                    Type = t.Type,
                    Status = status
                };
            }).ToArray();
        }

        private AgentStatus DetermineStatus(SystemResourceInfo resources, TargetStatusInfo[] targets)
        {
            // 장애: 감시 대상 중 하나라도 다운
            if (targets != null && targets.Any(t =>
                t.Status == TargetStatus.Stopped ||
                t.Status == TargetStatus.NotResponding ||
                t.Status == TargetStatus.NotFound))
            {
                return AgentStatus.Danger;
            }

            // 경고: CPU/메모리 임계치 초과
            if (_config.ResourceMonitoring != null && _config.ResourceMonitoring.Enabled)
            {
                if (resources.CpuPercent >= _config.ResourceMonitoring.CpuWarningPercent ||
                    resources.MemoryPercent >= _config.ResourceMonitoring.MemoryWarningPercent)
                {
                    return AgentStatus.Warning;
                }

                if (resources.Disks != null && resources.Disks.Any(d =>
                    d.Percent >= _config.ResourceMonitoring.DiskWarningPercent))
                {
                    return AgentStatus.Warning;
                }
            }

            return AgentStatus.Normal;
        }
    }
}
