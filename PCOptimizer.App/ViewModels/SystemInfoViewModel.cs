using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class SystemInfoViewModel : ObservableObject
    {
        private readonly SystemInfoService _systemInfo;
        private string _cpuInfo = "Loading...";
        private string _gpuInfo = "Loading...";
        private string _ramInfo = "Loading...";
        private string _osInfo = "Loading...";
        private string _diskInfo = "Loading...";
        private string _motherboardInfo = "Loading...";

        public string CpuInfo
        {
            get => _cpuInfo;
            set => SetProperty(ref _cpuInfo, value);
        }

        public string GpuInfo
        {
            get => _gpuInfo;
            set => SetProperty(ref _gpuInfo, value);
        }

        public string RamInfo
        {
            get => _ramInfo;
            set => SetProperty(ref _ramInfo, value);
        }

        public string OsInfo
        {
            get => _osInfo;
            set => SetProperty(ref _osInfo, value);
        }

        public string DiskInfo
        {
            get => _diskInfo;
            set => SetProperty(ref _diskInfo, value);
        }

        public string MotherboardInfo
        {
            get => _motherboardInfo;
            set => SetProperty(ref _motherboardInfo, value);
        }

        public SystemInfoViewModel()
        {
            _systemInfo = new SystemInfoService();
            LoadSystemInfo();
        }

        private void LoadSystemInfo()
        {
            var info = _systemInfo.GetSystemInfo();

            CpuInfo = $"{info.CpuName}\nCores: {info.CpuCores} cores";
            GpuInfo = _systemInfo.GetGpuInfo();
            RamInfo = $"Total: {info.TotalRamBytes / (1024.0 * 1024.0 * 1024.0):F2} GB\nFree: {info.FreeRamBytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
            OsInfo = $"Windows {info.OsVersion}\nPlatform: {info.OsName}";
            MotherboardInfo = _systemInfo.GetMotherboardInfo();

            if (info.Disks.Count > 0)
            {
                var disk = info.Disks[0];
                DiskInfo = $"{disk.Name}\nTotal: {disk.TotalBytes / (1024.0 * 1024.0 * 1024.0):F2} GB\nFree: {disk.FreeBytes / (1024.0 * 1024.0 * 1024.0):F2} GB";
            }
        }
    }
}
