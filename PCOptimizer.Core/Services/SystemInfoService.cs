using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using PCOptimizer.Core.Models;

namespace PCOptimizer.Core.Services
{
    public class SystemInfoService
    {
        private PerformanceCounter? _cpuCounter;

        public SystemInfo GetSystemInfo()
        {
            var info = new SystemInfo
            {
                CpuName = GetCpuName(),
                CpuCores = Environment.ProcessorCount,
                TotalRamBytes = GetTotalRam(),
                FreeRamBytes = GetFreeRam(),
                OsName = Environment.OSVersion.Platform.ToString(),
                OsVersion = Environment.OSVersion.Version.ToString(),
                Disks = GetDisks()
            };

            return info;
        }

        private string GetCpuName()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
                return searcher.Get().Cast<ManagementObject>()
                    .Select(mo => mo["Name"]?.ToString())
                    .FirstOrDefault() ?? "Unknown CPU";
            }
            catch { return "Unknown CPU"; }
        }

        private ulong GetTotalRam()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Capacity FROM Win32_PhysicalMemory");
                ulong total = 0;
                foreach (ManagementObject mo in searcher.Get())
                {
                    total += Convert.ToUInt64(mo["Capacity"] ?? 0);
                }
                return total;
            }
            catch { return 0; }
        }

        private ulong GetFreeRam()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT FreePhysicalMemory FROM Win32_OperatingSystem");
                foreach (ManagementObject mo in searcher.Get())
                {
                    // FreePhysicalMemory is in KB, convert to bytes
                    var freeKB = Convert.ToUInt64(mo["FreePhysicalMemory"] ?? 0);
                    return freeKB * 1024;
                }
            }
            catch { }
            return 0;
        }

        private List<DiskInfo> GetDisks()
        {
            var disks = new List<DiskInfo>();
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_LogicalDisk WHERE DriveType=3");
                foreach (ManagementObject mo in searcher.Get())
                {
                    disks.Add(new DiskInfo
                    {
                        Name = mo["Name"]?.ToString() ?? "",
                        TotalBytes = Convert.ToUInt64(mo["Size"] ?? 0),
                        FreeBytes = Convert.ToUInt64(mo["FreeSpace"] ?? 0)
                    });
                }
            }
            catch { }
            return disks;
        }

        public double GetCpuUsagePercent()
        {
            try
            {
                if (_cpuCounter == null)
                {
                    _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                    _cpuCounter.NextValue();
                    System.Threading.Thread.Sleep(100);
                }
                return _cpuCounter.NextValue();
            }
            catch { return 0; }
        }

        public void ClearMemoryCache()
        {
            try
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();

                if (Environment.OSVersion.Platform == PlatformID.Win32NT)
                {
                    SetProcessWorkingSetSize(Process.GetCurrentProcess().Handle,
                        (IntPtr)(-1), (IntPtr)(-1));
                }
            }
            catch { }
        }

        public string GetGpuInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController");
                var gpus = new List<string>();

                foreach (ManagementObject mo in searcher.Get())
                {
                    var name = mo["Name"]?.ToString() ?? "Unknown GPU";
                    var ram = Convert.ToUInt64(mo["AdapterRAM"] ?? 0);
                    var ramGB = ram / (1024.0 * 1024.0 * 1024.0);

                    if (ramGB > 0)
                        gpus.Add($"{name} ({ramGB:F1} GB)");
                    else
                        gpus.Add(name);
                }

                return gpus.Count > 0 ? string.Join("\n", gpus) : "Unknown GPU";
            }
            catch
            {
                return "Unknown GPU";
            }
        }

        public string GetMotherboardInfo()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT Product, Manufacturer FROM Win32_BaseBoard");
                foreach (ManagementObject mo in searcher.Get())
                {
                    var manufacturer = mo["Manufacturer"]?.ToString() ?? "";
                    var product = mo["Product"]?.ToString() ?? "";
                    return $"{manufacturer} {product}".Trim();
                }
            }
            catch { }
            return "Unknown Motherboard";
        }


        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);
    }
}
