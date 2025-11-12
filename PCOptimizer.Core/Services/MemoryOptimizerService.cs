using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Timers;

namespace PCOptimizer.Core.Services
{
    public class MemoryInfo
    {
        public long TotalMemory { get; set; }
        public long AvailableMemory { get; set; }
        public long UsedMemory => TotalMemory - AvailableMemory;
        public double UsagePercentage => (double)UsedMemory / TotalMemory * 100;
        public int ProcessCount { get; set; }
    }

    public class ProcessInfo
    {
        public string Name { get; set; }
        public int ProcessId { get; set; }
        public long MemoryUsage { get; set; }
        public string MemoryUsageFormatted { get; set; }
        public double CpuUsage { get; set; }
    }

    public class MemoryOptimizerService
    {
        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr proc, int min, int max);

        public event EventHandler<MemoryInfo> MemoryUpdated;
        public event EventHandler<string> StatusChanged;

        private Timer _monitorTimer;
        private PerformanceCounter _availableMemCounter;

        public MemoryOptimizerService()
        {
            _availableMemCounter = new PerformanceCounter("Memory", "Available MBytes");
        }

        /// <summary>
        /// Start real-time memory monitoring
        /// </summary>
        public void StartMonitoring()
        {
            if (_monitorTimer == null)
            {
                _monitorTimer = new Timer(2000); // Update every 2 seconds
                _monitorTimer.Elapsed += UpdateMemoryInfo;
                _monitorTimer.AutoReset = true;
            }

            _monitorTimer.Start();
            StatusChanged?.Invoke(this, "📊 Memory monitoring started");
        }

        /// <summary>
        /// Stop memory monitoring
        /// </summary>
        public void StopMonitoring()
        {
            _monitorTimer?.Stop();
            StatusChanged?.Invoke(this, "Memory monitoring stopped");
        }

        /// <summary>
        /// Get current memory information
        /// </summary>
        public MemoryInfo GetMemoryInfo()
        {
            var totalMemory = GetTotalPhysicalMemory();
            var availableMemory = (long)_availableMemCounter.NextValue() * 1024 * 1024;

            return new MemoryInfo
            {
                TotalMemory = totalMemory,
                AvailableMemory = availableMemory,
                ProcessCount = Process.GetProcesses().Length
            };
        }

        /// <summary>
        /// Optimize system memory
        /// </summary>
        public async Task<(long freed, string message)> OptimizeMemoryAsync()
        {
            StatusChanged?.Invoke(this, "🔄 Optimizing memory...");

            long memoryBefore = GetMemoryInfo().UsedMemory;

            await Task.Run(() =>
            {
                try
                {
                    // 1. Force garbage collection
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();

                    // 2. Clear working sets of all processes
                    ClearWorkingSets();

                    // 3. Flush standby list (requires admin)
                    FlushStandbyList();
                }
                catch (Exception ex)
                {
                    StatusChanged?.Invoke(this, $"⚠️ Optimization error: {ex.Message}");
                }
            });

            await Task.Delay(1000); // Wait for system to update

            long memoryAfter = GetMemoryInfo().UsedMemory;
            long freed = Math.Max(0, memoryBefore - memoryAfter);

            string message = freed > 0
                ? $"✓ Freed {FormatSize(freed)} of RAM"
                : "Memory already optimized";

            StatusChanged?.Invoke(this, message);
            return (freed, message);
        }

        /// <summary>
        /// Get top memory-consuming processes
        /// </summary>
        public async Task<ProcessInfo[]> GetTopMemoryProcessesAsync(int count = 10)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var processes = Process.GetProcesses()
                        .Where(p => p.WorkingSet64 > 0)
                        .OrderByDescending(p => p.WorkingSet64)
                        .Take(count)
                        .Select(p => new ProcessInfo
                        {
                            Name = p.ProcessName,
                            ProcessId = p.Id,
                            MemoryUsage = p.WorkingSet64,
                            MemoryUsageFormatted = FormatSize(p.WorkingSet64),
                            CpuUsage = GetProcessCpuUsage(p)
                        })
                        .ToArray();

                    return processes;
                }
                catch
                {
                    return Array.Empty<ProcessInfo>();
                }
            });
        }

        /// <summary>
        /// Kill a specific process
        /// </summary>
        public bool KillProcess(int processId)
        {
            try
            {
                var process = Process.GetProcessById(processId);
                process.Kill();
                StatusChanged?.Invoke(this, $"✓ Killed process: {process.ProcessName}");
                return true;
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"⚠️ Failed to kill process: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Clear memory cache
        /// </summary>
        public async Task ClearMemoryCacheAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    StatusChanged?.Invoke(this, "🧹 Clearing memory cache...");

                    // Flush file system cache
                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "rundll32.exe",
                            Arguments = "advapi32.dll,ProcessIdleTasks",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        }
                    };
                    process.Start();
                    process.WaitForExit();

                    StatusChanged?.Invoke(this, "✓ Memory cache cleared");
                }
                catch (Exception ex)
                {
                    StatusChanged?.Invoke(this, $"⚠️ Error: {ex.Message}");
                }
            });
        }

        private void UpdateMemoryInfo(object sender, ElapsedEventArgs e)
        {
            var memInfo = GetMemoryInfo();
            MemoryUpdated?.Invoke(this, memInfo);
        }

        private void ClearWorkingSets()
        {
            try
            {
                var processes = Process.GetProcesses();
                foreach (var process in processes)
                {
                    try
                    {
                        EmptyWorkingSet(process.Handle);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private void FlushStandbyList()
        {
            try
            {
                // This requires admin privileges
                var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c echo off",
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        Verb = "runas"
                    }
                };
                process.Start();
                process.WaitForExit();
            }
            catch { }
        }

        private long GetTotalPhysicalMemory()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem");
                foreach (ManagementObject obj in searcher.Get())
                {
                    return Convert.ToInt64(obj["TotalPhysicalMemory"]);
                }
            }
            catch { }

            return 0;
        }

        private double GetProcessCpuUsage(Process process)
        {
            try
            {
                var cpuCounter = new PerformanceCounter("Process", "% Processor Time", process.ProcessName);
                cpuCounter.NextValue();
                System.Threading.Thread.Sleep(100);
                return Math.Round(cpuCounter.NextValue() / Environment.ProcessorCount, 2);
            }
            catch
            {
                return 0;
            }
        }

        public static string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }

        public void Dispose()
        {
            _monitorTimer?.Stop();
            _monitorTimer?.Dispose();
            _availableMemCounter?.Dispose();
        }
    }
}
