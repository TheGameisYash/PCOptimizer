using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class MemoryOptimizerViewModel : ObservableObject
    {
        private readonly MemoryOptimizerService _memoryService;
        private readonly LicenseViewModel _licenseViewModel;

        // License properties
        public bool IsPro => _licenseViewModel.IsPro;
        public Visibility ProFeatureVisibility => _licenseViewModel.ProFeatureVisibility;
        public Visibility UpgradePromptVisibility => _licenseViewModel.UpgradePromptVisibility;
        public Visibility ProBadgeVisibility => _licenseViewModel.ProBadgeVisibility;

        // Memory stats
        private string _totalMemory = "0 GB";
        public string TotalMemory
        {
            get => _totalMemory;
            set => SetProperty(ref _totalMemory, value);
        }

        // ✅ ADD: Alias for XAML binding
        public string TotalMemoryText
        {
            get => _totalMemory;
            set => SetProperty(ref _totalMemory, value);
        }

        private string _usedMemory = "0 GB";
        public string UsedMemory
        {
            get => _usedMemory;
            set => SetProperty(ref _usedMemory, value);
        }

        // ✅ ADD: Alias for XAML binding
        public string UsedMemoryText
        {
            get => _usedMemory;
            set => SetProperty(ref _usedMemory, value);
        }

        private string _availableMemory = "0 GB";
        public string AvailableMemory
        {
            get => _availableMemory;
            set => SetProperty(ref _availableMemory, value);
        }

        // ✅ ADD: Alias for XAML binding
        public string AvailableMemoryText
        {
            get => _availableMemory;
            set => SetProperty(ref _availableMemory, value);
        }

        private double _memoryUsagePercentage;
        public double MemoryUsagePercentage
        {
            get => _memoryUsagePercentage;
            set => SetProperty(ref _memoryUsagePercentage, value);
        }

        // ✅ ADD: Alias for XAML binding
        public double RamUsagePercent
        {
            get => _memoryUsagePercentage;
            set => SetProperty(ref _memoryUsagePercentage, value);
        }

        private int _processCount;
        public int ProcessCount
        {
            get => _processCount;
            set => SetProperty(ref _processCount, value);
        }

        // ✅ ADD: Alias for XAML binding
        public int ActiveProcessCount
        {
            get => _processCount;
            set => SetProperty(ref _processCount, value);
        }

        private string _statusMessage = "Ready to optimize";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private bool _isMonitoring;
        public bool IsMonitoring
        {
            get => _isMonitoring;
            set => SetProperty(ref _isMonitoring, value);
        }

        public ObservableCollection<ProcessInfo> TopProcesses { get; set; }

        // Commands - Keep your original names
        public ICommand OptimizeCommand { get; }
        public ICommand StartMonitoringCommand { get; }
        public ICommand StopMonitoringCommand { get; }
        public ICommand RefreshProcessesCommand { get; }
        public ICommand KillProcessCommand { get; }
        public ICommand ClearCacheCommand { get; }
        public ICommand NavigateToLicenseCommand { get; }

        // ✅ ADD: Aliases for XAML bindings
        public ICommand OptimizeMemoryCommand => OptimizeCommand;
        public ICommand StartMonitorCommand => StartMonitoringCommand;

        public MemoryOptimizerViewModel(LicenseViewModel licenseViewModel)
        {
            _licenseViewModel = licenseViewModel;
            _memoryService = new MemoryOptimizerService();
            TopProcesses = new ObservableCollection<ProcessInfo>();

            // Initialize commands
            OptimizeCommand = new RelayCommand(async _ => await OptimizeMemory(), _ => IsPro);
            StartMonitoringCommand = new RelayCommand(_ => StartMonitoring(), _ => IsPro && !IsMonitoring);
            StopMonitoringCommand = new RelayCommand(_ => StopMonitoring(), _ => IsPro && IsMonitoring);
            RefreshProcessesCommand = new RelayCommand(async _ => await RefreshProcesses(), _ => IsPro);
            KillProcessCommand = new RelayCommand(param => KillProcess((int)param), _ => IsPro);
            ClearCacheCommand = new RelayCommand(async _ => await ClearCache(), _ => IsPro);
            NavigateToLicenseCommand = new RelayCommand(_ => NavigateToLicense());

            // Subscribe to service events
            _memoryService.MemoryUpdated += (sender, memInfo) =>
            {
                Application.Current.Dispatcher.Invoke(() => UpdateMemoryStats(memInfo));
            };

            _memoryService.StatusChanged += (sender, status) =>
            {
                Application.Current.Dispatcher.Invoke(() => StatusMessage = status);
            };

            // Subscribe to license changes
            _licenseViewModel.PropertyChanged += (sender, e) =>
            {
                if (e.PropertyName == nameof(LicenseViewModel.IsPro))
                {
                    OnPropertyChanged(nameof(IsPro));
                    OnPropertyChanged(nameof(ProFeatureVisibility));
                    OnPropertyChanged(nameof(UpgradePromptVisibility));
                    OnPropertyChanged(nameof(ProBadgeVisibility));
                }
            };

            // ✅ SILENT INITIALIZATION - Load stats without dialogs
            UpdateMemoryStats(_memoryService.GetMemoryInfo());
            StatusMessage = IsPro ? "Ready to optimize" : "🔒 PRO license required";
        }

        private async System.Threading.Tasks.Task OptimizeMemory()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            var (freed, message) = await _memoryService.OptimizeMemoryAsync();

            MessageBox.Show(
                message + "\n\nOptimization complete!",
                "Memory Optimized",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            UpdateMemoryStats(_memoryService.GetMemoryInfo());
            await RefreshProcesses();
        }

        private void StartMonitoring()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            _memoryService.StartMonitoring();
            IsMonitoring = true;
        }

        private void StopMonitoring()
        {
            _memoryService.StopMonitoring();
            IsMonitoring = false;
        }

        private async System.Threading.Tasks.Task RefreshProcesses()
        {
            if (!IsPro)
            {
                StatusMessage = "🔒 Memory Optimizer requires PRO license";
                return;
            }

            var processes = await _memoryService.GetTopMemoryProcessesAsync(15);

            TopProcesses.Clear();
            foreach (var proc in processes)
            {
                TopProcesses.Add(proc);
            }
        }

        private void KillProcess(int processId)
        {
            var result = MessageBox.Show(
                "Are you sure you want to end this process?\n\nThis may cause data loss.",
                "Confirm Kill Process",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _memoryService.KillProcess(processId);
                _ = RefreshProcesses();
            }
        }

        private async System.Threading.Tasks.Task ClearCache()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            await _memoryService.ClearMemoryCacheAsync();
            UpdateMemoryStats(_memoryService.GetMemoryInfo());
        }

        private void UpdateMemoryStats(MemoryInfo memInfo)
        {
            TotalMemory = MemoryOptimizerService.FormatSize(memInfo.TotalMemory);
            UsedMemory = MemoryOptimizerService.FormatSize(memInfo.UsedMemory);
            AvailableMemory = MemoryOptimizerService.FormatSize(memInfo.AvailableMemory);
            MemoryUsagePercentage = memInfo.UsagePercentage;
            ProcessCount = memInfo.ProcessCount;

            // ✅ Notify XAML bindings
            OnPropertyChanged(nameof(TotalMemoryText));
            OnPropertyChanged(nameof(UsedMemoryText));
            OnPropertyChanged(nameof(AvailableMemoryText));
            OnPropertyChanged(nameof(RamUsagePercent));
            OnPropertyChanged(nameof(ActiveProcessCount));
        }

        private void ShowProRequiredMessage()
        {
            MessageBox.Show(
                "🔒 Memory Optimizer is a PRO feature!\n\n" +
                "Upgrade to unlock:\n" +
                "• Real-time memory monitoring\n" +
                "• One-click optimization\n" +
                "• Process management\n" +
                "• Memory cache clearing\n" +
                "• Advanced RAM optimization",
                "PRO Feature Required",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void NavigateToLicense()
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "https://yourwebsite.com/buy-pro",
                UseShellExecute = true
            });
        }
    }
}
