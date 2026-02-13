using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using WinMonitor.Common.Models;

namespace WinMonitor.AgentService.Services
{
    public class SystemResourceCollector
    {
        private readonly PerformanceCounter _cpuCounter;
        private double _lastCpuValue;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;

            public MEMORYSTATUSEX()
            {
                dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            }
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);

        public SystemResourceCollector()
        {
            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total", true);
                _cpuCounter.NextValue(); // warm-up (첫 호출은 항상 0 반환)
            }
            catch (Exception ex)
            {
                Logger.Log("PerformanceCounter init failed, will use WMI fallback: " + ex.Message);
            }
        }

        public SystemResourceInfo Collect()
        {
            var info = new SystemResourceInfo();

            info.CpuPercent = GetCpuUsage();

            try
            {
                var memStatus = new MEMORYSTATUSEX();
                if (GlobalMemoryStatusEx(memStatus))
                {
                    var totalBytes = (double)memStatus.ullTotalPhys;
                    var availBytes = (double)memStatus.ullAvailPhys;
                    var usedBytes = totalBytes - availBytes;

                    info.MemoryTotalGB = Math.Round(totalBytes / (1024 * 1024 * 1024), 1);
                    info.MemoryUsedGB = Math.Round(usedBytes / (1024 * 1024 * 1024), 1);
                    info.MemoryPercent = memStatus.dwMemoryLoad;
                }
                else
                {
                    CollectMemoryWMI(info);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Memory collection error: " + ex.Message);
                try { CollectMemoryWMI(info); } catch { }
            }

            try
            {
                info.Disks = DriveInfo.GetDrives()
                    .Where(d => d.IsReady && d.DriveType == DriveType.Fixed)
                    .Select(d => new DiskInfo
                    {
                        DriveLetter = d.Name.Substring(0, 2),
                        TotalGB = Math.Round(d.TotalSize / (1024.0 * 1024 * 1024), 1),
                        UsedGB = Math.Round((d.TotalSize - d.AvailableFreeSpace) / (1024.0 * 1024 * 1024), 1),
                        Percent = Math.Round((d.TotalSize - d.AvailableFreeSpace) / (double)d.TotalSize * 100, 1)
                    }).ToArray();
            }
            catch (Exception ex)
            {
                Logger.Log("Disk collection error: " + ex.Message);
                info.Disks = new DiskInfo[0];
            }

            return info;
        }

        private void CollectMemoryWMI(SystemResourceInfo info)
        {
            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem"))
            {
                foreach (ManagementObject obj in searcher.Get())
                {
                    var totalKB = Convert.ToDouble(obj["TotalVisibleMemorySize"]);
                    var freeKB = Convert.ToDouble(obj["FreePhysicalMemory"]);
                    info.MemoryTotalGB = Math.Round(totalKB / (1024 * 1024), 1);
                    info.MemoryUsedGB = Math.Round((totalKB - freeKB) / (1024 * 1024), 1);
                    info.MemoryPercent = Math.Round((totalKB - freeKB) / totalKB * 100, 1);
                }
            }
        }

        private double GetCpuUsage()
        {
            try
            {
                if (_cpuCounter != null)
                {
                    _lastCpuValue = Math.Round(_cpuCounter.NextValue(), 1);
                    return _lastCpuValue;
                }
            }
            catch { }

            // WMI fallback
            try
            {
                using (var searcher = new ManagementObjectSearcher(
                    "SELECT LoadPercentage FROM Win32_Processor"))
                {
                    double total = 0;
                    int count = 0;
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        total += Convert.ToDouble(obj["LoadPercentage"]);
                        count++;
                    }
                    _lastCpuValue = count > 0 ? Math.Round(total / count, 1) : 0;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("CPU collection error: " + ex.Message);
            }
            return _lastCpuValue;
        }
    }
}
