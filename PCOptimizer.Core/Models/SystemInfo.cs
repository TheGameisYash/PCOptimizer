using System.Collections.Generic;

namespace PCOptimizer.Core.Models
{
    public class SystemInfo
    {
        public string CpuName { get; set; } = string.Empty;
        public int CpuCores { get; set; }
        public ulong TotalRamBytes { get; set; }
        public ulong FreeRamBytes { get; set; }
        public string OsName { get; set; } = string.Empty;
        public string OsVersion { get; set; } = string.Empty;
        public List<DiskInfo> Disks { get; set; } = new();
    }

    public class DiskInfo
    {
        public string Name { get; set; } = string.Empty;
        public ulong TotalBytes { get; set; }
        public ulong FreeBytes { get; set; }
    }
}
