using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using PCOptimizer.Core.Services;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class GameBoosterViewModel : ObservableObject
    {
        private readonly GameBoosterService _gameBoosterService;
        private readonly LicenseViewModel _licenseViewModel;

        // License properties
        public bool IsPro => _licenseViewModel.IsPro;
        public Visibility ProFeatureVisibility => _licenseViewModel.ProFeatureVisibility;
        public Visibility UpgradePromptVisibility => _licenseViewModel.UpgradePromptVisibility;
        public Visibility ProBadgeVisibility => _licenseViewModel.ProBadgeVisibility;

        // UI Properties
        private string _statusMessage = "Game Booster is ready";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private bool _isEnabled;
        public bool IsEnabled
        {
            get => _isEnabled;
            set => SetProperty(ref _isEnabled, value);
        }

        private string _currentGame = "No game detected";
        public string CurrentGame
        {
            get => _currentGame;
            set => SetProperty(ref _currentGame, value);
        }

        // ✅ ADD: Alias for XAML binding
        public string CurrentGameName
        {
            get => _currentGame;
            set => SetProperty(ref _currentGame, value);
        }

        private bool _isGameRunning;
        public bool IsGameRunning
        {
            get => _isGameRunning;
            set => SetProperty(ref _isGameRunning, value);
        }

        public ObservableCollection<string> RunningGames { get; set; }
        public ObservableCollection<OptimizationStatus> OptimizationStats { get; set; }

        // Commands
        public ICommand EnableBoosterCommand { get; }
        public ICommand DisableBoosterCommand { get; }
        public ICommand ManualBoostCommand { get; }
        public ICommand RefreshGamesCommand { get; }
        public ICommand NavigateToLicenseCommand { get; }

        // ✅ ADD: Aliases for XAML bindings
        public ICommand EnableTurboModeCommand => EnableBoosterCommand;
        public ICommand DisableTurboModeCommand => DisableBoosterCommand;
        public ICommand UpgradeCommand => NavigateToLicenseCommand;

        public GameBoosterViewModel(LicenseViewModel licenseViewModel)
        {
            _licenseViewModel = licenseViewModel;
            _gameBoosterService = new GameBoosterService();

            RunningGames = new ObservableCollection<string>();
            OptimizationStats = new ObservableCollection<OptimizationStatus>();

            // Initialize commands
            EnableBoosterCommand = new RelayCommand(_ => EnableBooster(), _ => !IsEnabled);
            DisableBoosterCommand = new RelayCommand(_ => DisableBooster(), _ => IsEnabled);
            ManualBoostCommand = new RelayCommand(param => ManualBoost(param?.ToString()), _ => IsPro);
            RefreshGamesCommand = new RelayCommand(_ => RefreshGames(), _ => IsPro);
            NavigateToLicenseCommand = new RelayCommand(_ => NavigateToLicense());

            // Subscribe to service events
            _gameBoosterService.StatusChanged += (sender, status) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    StatusMessage = status;
                });
            };

            _gameBoosterService.GameDetected += (sender, gameName) =>
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    CurrentGame = gameName;
                    IsGameRunning = true;
                    StatusMessage = $"🎮 {gameName} detected and optimized!";
                    OnPropertyChanged(nameof(CurrentGameName));
                });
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

            StatusMessage = IsPro ? "Game Booster ready" : "🔒 PRO license required";
        }

        private void EnableBooster()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            _gameBoosterService.Start();
            IsEnabled = true;
            StatusMessage = "✅ Turbo Mode Enabled!";
            UpdateOptimizationStats();
        }

        private void DisableBooster()
        {
            _gameBoosterService.Stop();
            IsEnabled = false;
            CurrentGame = "No game detected";
            IsGameRunning = false;
            StatusMessage = "Turbo Mode Disabled";
            OnPropertyChanged(nameof(CurrentGameName));
            UpdateOptimizationStats();
        }

        private async void ManualBoost(string gameName)
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            if (string.IsNullOrWhiteSpace(gameName))
                return;

            var success = await _gameBoosterService.BoostGameAsync(gameName);
            if (success)
            {
                CurrentGame = gameName;
                IsGameRunning = true;
                OnPropertyChanged(nameof(CurrentGameName));
                UpdateOptimizationStats();
            }
        }

        private void RefreshGames()
        {
            if (!IsPro)
            {
                StatusMessage = "🔒 Game Booster requires PRO license";
                return;
            }

            var games = _gameBoosterService.GetRunningGames();

            RunningGames.Clear();
            foreach (var game in games)
            {
                RunningGames.Add(game);
            }

            UpdateOptimizationStats();

            StatusMessage = games.Any()
                ? $"Found {games.Count} running game(s)"
                : "No games detected";
        }

        private void UpdateOptimizationStats()
        {
            var stats = _gameBoosterService.GetOptimizationStatus();

            OptimizationStats.Clear();
            foreach (var stat in stats)
            {
                OptimizationStats.Add(new OptimizationStatus
                {
                    Name = stat.Key,
                    IsActive = stat.Value,
                    Icon = stat.Value ? "✅" : "⭕"
                });
            }
        }

        private void ShowProRequiredMessage()
        {
            MessageBox.Show(
                "🔒 Game Booster is a PRO feature!\n\n" +
                "Upgrade to unlock:\n" +
                "• Automatic game detection\n" +
                "• FPS optimization\n" +
                "• Background app killer\n" +
                "• High priority gaming mode\n" +
                "• RAM optimization",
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

    public class OptimizationStatus : ObservableObject
    {
        public string Name { get; set; }
        public bool IsActive { get; set; }
        public string Icon { get; set; }
    }
}
