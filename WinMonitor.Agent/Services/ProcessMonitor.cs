using System;
using System.Diagnostics;
using System.Linq;
using WinMonitor.Common.Enums;
using WinMonitor.Common.Models;

namespace WinMonitor.Agent.Services
{
    public class ProcessMonitor
    {
        public TargetStatus CheckProcess(string processName)
        {
            var procs = Process.GetProcessesByName(processName);
            if (procs.Length == 0)
                return TargetStatus.NotFound;

            foreach (var p in procs)
            {
                try
                {
                    if (!p.Responding)
                        return TargetStatus.NotResponding;
                }
                catch { }
                finally { p.Dispose(); }
            }
            return TargetStatus.Running;
        }

        public ProcessResourceInfo[] GetMonitoredProcesses(MonitorTarget[] targets)
        {
            if (targets == null) return new ProcessResourceInfo[0];

            var processTargets = targets
                .Where(t => t.Type == MonitorTargetType.Process)
                .ToArray();

            var result = new System.Collections.Generic.List<ProcessResourceInfo>();

            foreach (var target in processTargets)
            {
                var procs = Process.GetProcessesByName(target.Name);
                foreach (var p in procs)
                {
                    try
                    {
                        result.Add(new ProcessResourceInfo
                        {
                            Name = p.ProcessName,
                            Pid = p.Id,
                            CpuPercent = 0,
                            MemoryMB = GetPrivateWorkingSetMB(p.ProcessName, p.Id, p.WorkingSet64),
                            Responding = p.Responding
                        });
                    }
                    catch { }
                    finally { p.Dispose(); }
                }

                if (procs.Length == 0)
                {
                    result.Add(new ProcessResourceInfo
                    {
                        Name = target.Name,
                        Pid = 0,
                        CpuPercent = 0,
                        MemoryMB = 0,
                        Responding = false
                    });
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// Private Working Set (작업 관리자 "메모리" 열과 동일한 값)
        /// PerformanceCounter로 조회, 실패 시 WorkingSet64 폴백
        /// </summary>
        private double GetPrivateWorkingSetMB(string processName, int pid, long fallbackWorkingSet)
        {
            try
            {
                // 인스턴스명으로 직접 조회 시도
                var instanceName = FindPerformanceCounterInstance(processName, pid);
                if (instanceName != null)
                {
                    using (var counter = new PerformanceCounter("Process", "Working Set - Private", instanceName, true))
                    {
                        return counter.NextValue() / (1024 * 1024);
                    }
                }
            }
            catch { }

            // 폴백: WorkingSet64
            return fallbackWorkingSet / (1024.0 * 1024.0);
        }

        /// <summary>
        /// PID에 해당하는 PerformanceCounter 인스턴스명 찾기
        /// (동일 프로세스명 여러 개일 때 processName#1, #2, ... 형태)
        /// </summary>
        private string FindPerformanceCounterInstance(string processName, int pid)
        {
            try
            {
                // 첫 번째: 기본 인스턴스명 (번호 없음)
                using (var pidCounter = new PerformanceCounter("Process", "ID Process", processName, true))
                {
                    if ((int)pidCounter.NextValue() == pid)
                        return processName;
                }
            }
            catch { }

            // 동일 이름 프로세스가 여러 개인 경우 #1, #2, ... 탐색
            for (int i = 1; i <= 20; i++)
            {
                var instance = processName + "#" + i;
                try
                {
                    using (var pidCounter = new PerformanceCounter("Process", "ID Process", instance, true))
                    {
                        if ((int)pidCounter.NextValue() == pid)
                            return instance;
                    }
                }
                catch
                {
                    break; // 더 이상 인스턴스 없음
                }
            }

            return null;
        }
    }
}
