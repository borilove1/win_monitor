using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using WinMonitor.Common.Models;

namespace WinMonitor.Agent.Services
{
    public class SystemResourceCollector
    {
        private DateTime _lastCpuCheck = DateTime.MinValue;
        private double _lastCpuValue;

        // Windows API — 작업 관리자와 동일한 메모리 정보
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private class MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;       // 메모리 사용률 % (작업 관리자와 동일)
            public ulong ullTotalPhys;      // 전체 물리 메모리 (bytes)
            public ulong ullAvailPhys;      // 사용 가능한 물리 메모리 (bytes)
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

        public SystemResourceInfo Collect()
        {
            var info = new SystemResourceInfo();

            // CPU
            info.CpuPercent = GetCpuUsage();

            // Memory — GlobalMemoryStatusEx (작업 관리자와 동일한 값)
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
                    info.MemoryPercent = memStatus.dwMemoryLoad; // 작업 관리자와 동일한 %
                }
                else
                {
                    // 실패 시 WMI 폴백
                    CollectMemoryWMI(info);
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Memory collection error: " + ex.Message);
                try { CollectMemoryWMI(info); } catch { }
            }

            // Disk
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
                    _lastCpuCheck = DateTime.Now;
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
