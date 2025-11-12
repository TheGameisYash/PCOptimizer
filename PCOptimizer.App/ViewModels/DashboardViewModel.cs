using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class DashboardViewModel : ObservableObject
    {
        private readonly LicenseViewModel _licenseViewModel;
        private readonly SystemInfoService _systemInfo;
        private readonly DiskCleanerService _diskCleaner;
        private readonly StartupService _startupService;
        private readonly MemoryOptimizerService _memoryService;
        private DispatcherTimer _updateTimer;

        public bool IsPro => _licenseViewModel?.IsPro ?? false;

        // Real-time fields
        private string _cpuName = "Loading...";
        private double _cpuUsage = 0;
        private string _ramUsageText = "Loading...";
        private double _ramUsagePercent = 0;
        private string _diskUsageText = "Loading...";
        private double _diskUsagePercent = 0;
        private int _startupItemsCount = 0;
        private string _statusMessage = "System ready";

        public string CpuName
        {
            get => _cpuName;
            set => SetProperty(ref _cpuName, value);
        }

        public double CpuUsage
        {
            get => _cpuUsage;
            set => SetProperty(ref _cpuUsage, value);
        }

        public string RamUsageText
        {
            get => _ramUsageText;
            set => SetProperty(ref _ramUsageText, value);
        }

        public double RamUsagePercent
        {
            get => _ramUsagePercent;
            set => SetProperty(ref _ramUsagePercent, value);
        }

        public string DiskUsageText
        {
            get => _diskUsageText;
            set => SetProperty(ref _diskUsageText, value);
        }

        public double DiskUsagePercent
        {
            get => _diskUsagePercent;
            set => SetProperty(ref _diskUsagePercent, value);
        }

        public int StartupItemsCount
        {
            get => _startupItemsCount;
            set => SetProperty(ref _startupItemsCount, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // Commands
        public ICommand QuickOptimizeCommand { get; }
        public ICommand CleanTempCommand { get; }
        public ICommand OptimizeMemoryCommand { get; }
        public ICommand OptimizeStartupCommand { get; }
        public ICommand QuickCleanCommand { get; }
        public ICommand QuickBoostCommand { get; }

        public DashboardViewModel(LicenseViewModel licenseViewModel)
        {
            _licenseViewModel = licenseViewModel ?? throw new ArgumentNullException(nameof(licenseViewModel));

            _systemInfo = new SystemInfoService();
            _diskCleaner = new DiskCleanerService();
            _startupService = new StartupService();
            _memoryService = new MemoryOptimizerService();

            // Commands
            QuickOptimizeCommand = new RelayCommand(async _ => await ExecuteQuickOptimize());
            CleanTempCommand = new RelayCommand(async _ => await ExecuteCleanTemp());
            OptimizeMemoryCommand = new RelayCommand(async _ => await ExecuteOptimizeMemory());
            OptimizeStartupCommand = new RelayCommand(_ => ExecuteOptimizeStartup());
            QuickCleanCommand = new RelayCommand(async _ => await QuickClean());
            QuickBoostCommand = new RelayCommand(async _ => await QuickBoost());

            // Subscribe to license changes
            _licenseViewModel.PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == nameof(LicenseViewModel.IsPro))
                {
                    OnPropertyChanged(nameof(IsPro));
                }
            };

            // ✅ Initialize async
            _ = InitializeAsync();
        }

        private async Task InitializeAsync()
        {
            try
            {
                await Task.Run(() =>
                {
                    try
                    {
                        var info = _systemInfo.GetSystemInfo();
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            CpuName = info.CpuName;
                        });
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"LoadSystemInfo error: {ex.Message}");
                    }
                });

                await Task.Delay(100);
                UpdateRealTimeStats();

                Application.Current.Dispatcher.Invoke(() =>
                {
                    _updateTimer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromSeconds(2)
                    };
                    _updateTimer.Tick += (s, e) => UpdateRealTimeStats();
                    _updateTimer.Start();
                });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Dashboard init error: {ex.Message}");
                StatusMessage = "Dashboard loaded";
            }
        }

        private void UpdateRealTimeStats()
        {
            Task.Run(() =>
            {
                try
                {
                    var info = _systemInfo.GetSystemInfo();
                    var cpuUsage = _systemInfo.GetCpuUsagePercent();

                    var ramUsed = info.TotalRamBytes - info.FreeRamBytes;
                    var ramUsedGB = ramUsed / (1024.0 * 1024.0 * 1024.0);
                    var ramTotalGB = info.TotalRamBytes / (1024.0 * 1024.0 * 1024.0);
                    var ramPercent = (ramUsed / (double)info.TotalRamBytes) * 100;
                    var ramText = $"{ramUsedGB:F1} / {ramTotalGB:F1} GB";

                    double diskPercent = 0;
                    string diskText = "N/A";

                    if (info.Disks.Count > 0)
                    {
                        var disk = info.Disks[0];
                        var diskUsed = disk.TotalBytes - disk.FreeBytes;
                        var diskUsedGB = diskUsed / (1024.0 * 1024.0 * 1024.0);
                        var diskTotalGB = disk.TotalBytes / (1024.0 * 1024.0 * 1024.0);
                        diskPercent = (diskUsed / (double)disk.TotalBytes) * 100;
                        diskText = $"{diskUsedGB:F1} / {diskTotalGB:F1} GB";
                    }

                    var startupCount = _startupService.GetStartupEntries().Count;

                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        CpuUsage = cpuUsage;
                        RamUsagePercent = ramPercent;
                        RamUsageText = ramText;
                        DiskUsagePercent = diskPercent;
                        DiskUsageText = diskText;
                        StartupItemsCount = startupCount;
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"UpdateRealTimeStats error: {ex.Message}");
                }
            });
        }

        private async Task ExecuteQuickOptimize()
        {
            try
            {
                StatusMessage = "Running Quick Optimize...";
                var cleanResult = await _diskCleaner.CleanJunkFilesAsync();
                await Task.Run(() => _systemInfo.ClearMemoryCache());

                if (IsPro)
                {
                    await _memoryService.OptimizeMemoryAsync();
                }

                StatusMessage = $"✓ Optimization complete! Freed {DiskCleanerService.FormatSize(cleanResult.SpaceFreed)}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Error: {ex.Message}";
            }
        }

        private async Task ExecuteCleanTemp()
        {
            try
            {
                StatusMessage = "Cleaning temporary files...";
                var result = await _diskCleaner.CleanJunkFilesAsync(
                    new System.Collections.Generic.List<string> { "Temporary Files" });
                StatusMessage = $"✓ Cleaned {result.FilesDeleted} temporary files!";
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Error: {ex.Message}";
            }
        }

        private async Task ExecuteOptimizeMemory()
        {
            if (!IsPro)
            {
                await Task.Run(() => _systemInfo.ClearMemoryCache());
                StatusMessage = "✓ Memory cleared. Upgrade to PRO for advanced optimization.";
                return;
            }

            StatusMessage = "Optimizing memory...";
            var (freed, message) = await _memoryService.OptimizeMemoryAsync();
            StatusMessage = message ?? "✓ Memory optimized.";
        }

        private void ExecuteOptimizeStartup()
        {
            StatusMessage = "Opening Startup Manager...";
        }

        private async Task QuickClean()
        {
            try
            {
                StatusMessage = "🧹 Cleaning junk files...";
                var result = await _diskCleaner.CleanJunkFilesAsync();
                StatusMessage = $"✅ Cleaned {result.FilesDeleted} files! Freed {DiskCleanerService.FormatSize(result.SpaceFreed)}";
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Error: {ex.Message}";
            }
        }

        private async Task QuickBoost()
        {
            try
            {
                if (!IsPro)
                {
                    StatusMessage = "🔒 Quick Boost requires PRO license";
                    return;
                }

                StatusMessage = "⚡ Optimizing memory...";
                var (freed, message) = await _memoryService.OptimizeMemoryAsync();
                StatusMessage = message ?? "✓ Memory optimization complete.";
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Error: {ex.Message}";
            }
        }
    }
}
