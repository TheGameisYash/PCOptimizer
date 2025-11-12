using System;
using System.ComponentModel;
using System.Windows.Input;
using PCOptimizer.Shared.Helpers;
using PCOptimizer.License;
using PCOptimizer.App.Services;

namespace PCOptimizer.App.ViewModels
{
    public class MainViewModel : ObservableObject
    {
        private readonly LicenseClient _licenseClient;
        private readonly WpfUpdateService _updateService;
        private object? _currentView;
        private bool _isProActive;

        public LicenseViewModel LicenseViewModel { get; }

        // Lazy-loaded ViewModels
        private DashboardViewModel? _dashboardViewModel;
        private GameBoosterViewModel? _gameBoosterViewModel;
        private MemoryOptimizerViewModel? _memoryOptimizerViewModel;
        private DiskCleanerViewModel? _diskCleanerViewModel;
        private StartupManagerViewModel? _startupManagerViewModel;
        private NetworkOptimizerViewModel? _networkOptimizerViewModel;
        private PowerManagerViewModel? _powerManagerViewModel;
        private ServicesViewModel? _servicesViewModel;
        private SettingsViewModel? _settingsViewModel;
        private SystemInfoViewModel? _systemInfoViewModel;
        private BackupViewModel? _backupViewModel;

        public object? CurrentView
        {
            get => _currentView;
            set => SetProperty(ref _currentView, value);
        }

        public bool IsProActive
        {
            get => _isProActive;
            set => SetProperty(ref _isProActive, value);
        }

        // Navigation commands
        public ICommand NavigateDashboardCommand { get; }
        public ICommand NavigateQuickOptimizeCommand { get; }
        public ICommand NavigateStartupCommand { get; }
        public ICommand NavigateServicesCommand { get; }
        public ICommand NavigateDiskCleanerCommand { get; }
        public ICommand NavigateMemoryCommand { get; }
        public ICommand NavigatePowerCommand { get; }
        public ICommand NavigateNetworkCommand { get; }
        public ICommand NavigateGameBoosterCommand { get; }
        public ICommand NavigateSystemInfoCommand { get; }
        public ICommand NavigatePerformanceCommand { get; }
        public ICommand NavigateBackupCommand { get; }
        public ICommand NavigateLicenseCommand { get; }
        public ICommand NavigateSettingsCommand { get; }

        public MainViewModel(WpfUpdateService updateService)
        {
            _licenseClient = new LicenseClient();
            _updateService = updateService;

            // Initialize LicenseViewModel first
            LicenseViewModel = new LicenseViewModel();

            // Setup navigation commands
            NavigateDashboardCommand = new RelayCommand(_ => CurrentView = GetDashboardViewModel());
            NavigateQuickOptimizeCommand = new RelayCommand(_ => CurrentView = GetDashboardViewModel());
            NavigateStartupCommand = new RelayCommand(_ => CurrentView = GetStartupManagerViewModel());
            NavigateServicesCommand = new RelayCommand(_ => CurrentView = GetServicesViewModel());
            NavigateDiskCleanerCommand = new RelayCommand(_ => CurrentView = GetDiskCleanerViewModel());
            NavigateMemoryCommand = new RelayCommand(_ => CurrentView = GetMemoryOptimizerViewModel());
            NavigatePowerCommand = new RelayCommand(_ => CurrentView = GetPowerManagerViewModel());
            NavigateNetworkCommand = new RelayCommand(_ => CurrentView = GetNetworkOptimizerViewModel());
            NavigateGameBoosterCommand = new RelayCommand(_ => CurrentView = GetGameBoosterViewModel());
            NavigateSystemInfoCommand = new RelayCommand(_ => CurrentView = GetSystemInfoViewModel());
            NavigatePerformanceCommand = new RelayCommand(_ => CurrentView = GetSystemInfoViewModel());
            NavigateBackupCommand = new RelayCommand(_ => CurrentView = GetBackupViewModel());
            NavigateLicenseCommand = new RelayCommand(_ => CurrentView = LicenseViewModel);
            NavigateSettingsCommand = new RelayCommand(_ => CurrentView = GetSettingsViewModel());

            // Set Dashboard as default view immediately
            CurrentView = GetDashboardViewModel();

            // Keep IsProActive in sync
            IsProActive = LicenseViewModel.IsPro;
            LicenseViewModel.PropertyChanged += LicenseViewModel_PropertyChanged;

            // Check license in background
            _ = CheckLicenseStatusAsync();
        }

        // LAZY LOADING METHODS
        private DashboardViewModel GetDashboardViewModel()
        {
            if (_dashboardViewModel == null)
            {
                _dashboardViewModel = new DashboardViewModel(LicenseViewModel);
            }
            return _dashboardViewModel;
        }

        private GameBoosterViewModel GetGameBoosterViewModel()
        {
            if (_gameBoosterViewModel == null)
            {
                _gameBoosterViewModel = new GameBoosterViewModel(LicenseViewModel);
            }
            return _gameBoosterViewModel;
        }

        private MemoryOptimizerViewModel GetMemoryOptimizerViewModel()
        {
            if (_memoryOptimizerViewModel == null)
            {
                _memoryOptimizerViewModel = new MemoryOptimizerViewModel(LicenseViewModel);
            }
            return _memoryOptimizerViewModel;
        }

        private DiskCleanerViewModel GetDiskCleanerViewModel()
        {
            if (_diskCleanerViewModel == null)
            {
                _diskCleanerViewModel = new DiskCleanerViewModel(LicenseViewModel);
            }
            return _diskCleanerViewModel;
        }

        private StartupManagerViewModel GetStartupManagerViewModel()
        {
            if (_startupManagerViewModel == null)
            {
                _startupManagerViewModel = new StartupManagerViewModel();
            }
            return _startupManagerViewModel;
        }

        private NetworkOptimizerViewModel GetNetworkOptimizerViewModel()
        {
            if (_networkOptimizerViewModel == null)
            {
                _networkOptimizerViewModel = new NetworkOptimizerViewModel();
            }
            return _networkOptimizerViewModel;
        }

        private PowerManagerViewModel GetPowerManagerViewModel()
        {
            if (_powerManagerViewModel == null)
            {
                _powerManagerViewModel = new PowerManagerViewModel();
            }
            return _powerManagerViewModel;
        }

        private ServicesViewModel GetServicesViewModel()
        {
            if (_servicesViewModel == null)
            {
                _servicesViewModel = new ServicesViewModel();
            }
            return _servicesViewModel;
        }

        private SettingsViewModel GetSettingsViewModel()
        {
            if (_settingsViewModel == null)
            {
                // ✅ FIXED: Pass the injected update service
                _settingsViewModel = new SettingsViewModel(_updateService);
            }
            return _settingsViewModel;
        }

        private SystemInfoViewModel GetSystemInfoViewModel()
        {
            if (_systemInfoViewModel == null)
            {
                _systemInfoViewModel = new SystemInfoViewModel();
            }
            return _systemInfoViewModel;
        }

        private BackupViewModel GetBackupViewModel()
        {
            if (_backupViewModel == null)
            {
                _backupViewModel = new BackupViewModel();
            }
            return _backupViewModel;
        }

        private void LicenseViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(LicenseViewModel.IsPro))
            {
                IsProActive = LicenseViewModel.IsPro;
            }
        }

        private async System.Threading.Tasks.Task CheckLicenseStatusAsync()
        {
            try
            {
                var (isValid, type, _, _, _) = await _licenseClient.ValidateLicenseAsync();
                var isPro = isValid && type?.ToLower() == "pro";

                IsProActive = isPro;
                LicenseViewModel.IsPro = isPro;

                System.Diagnostics.Debug.WriteLine($"License Status: {type?.ToUpper() ?? "FREE"}, IsProActive: {IsProActive}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"License check error: {ex.Message}");
                IsProActive = false;
                LicenseViewModel.IsPro = false;
            }
        }
    }
}
