using System;
using System.Diagnostics;
using System.Timers;

namespace PCOptimizer.App.Services
{
    public class PerformanceData
    {
        public float CpuUsage { get; set; }
        public float RamUsage { get; set; }
        public long RamAvailable { get; set; }
        public long RamTotal { get; set; }
        public int ProcessCount { get; set; }
        public float DiskUsage { get; set; }
    }

    public class PerformanceMonitorService
    {
        private Timer _updateTimer;
        private PerformanceCounter _cpuCounter;
        private PerformanceCounter _ramCounter;

        public event EventHandler<PerformanceData> DataUpdated;

        public void Start()
        {
            _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            _ramCounter = new PerformanceCounter("Memory", "Available MBytes");

            _updateTimer = new Timer(1000);
            _updateTimer.Elapsed += UpdatePerformanceData;
            _updateTimer.Start();
        }

        public void Stop()
        {
            _updateTimer?.Stop();
            _cpuCounter?.Dispose();
            _ramCounter?.Dispose();
        }

        private void UpdatePerformanceData(object sender, ElapsedEventArgs e)
        {
            try
            {
                var data = new PerformanceData
                {
                    CpuUsage = _cpuCounter.NextValue(),
                    RamAvailable = (long)_ramCounter.NextValue() * 1024 * 1024,
                    ProcessCount = Process.GetProcesses().Length
                };

                // Calculate RAM usage
                var totalRam = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
                data.RamTotal = totalRam;
                data.RamUsage = ((float)(totalRam - data.RamAvailable) / totalRam) * 100;

                DataUpdated?.Invoke(this, data);
            }
            catch { }
        }
    }
}
