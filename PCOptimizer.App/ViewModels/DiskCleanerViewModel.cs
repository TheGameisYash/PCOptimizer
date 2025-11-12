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
    public class DiskCleanerViewModel : ObservableObject
    {
        private readonly DiskCleanerService _diskCleanerService;
        private readonly LicenseViewModel _licenseViewModel;

        // License-related properties
        public bool IsPro => _licenseViewModel.IsPro;
        public Visibility ProFeatureVisibility => _licenseViewModel.ProFeatureVisibility;
        public Visibility UpgradePromptVisibility => _licenseViewModel.UpgradePromptVisibility;
        public Visibility ProBadgeVisibility => _licenseViewModel.ProBadgeVisibility;

        // UI Properties
        private string _statusMessage = "Ready to scan";
        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        private int _scanProgress;
        public int ScanProgress
        {
            get => _scanProgress;
            set => SetProperty(ref _scanProgress, value);
        }

        private string _totalJunkSize = "0 B";
        public string TotalJunkSize
        {
            get => _totalJunkSize;
            set => SetProperty(ref _totalJunkSize, value);
        }

        // ✅ ADD: Alias for XAML binding
        public string TotalJunkSizeText
        {
            get => _totalJunkSize;
            set => SetProperty(ref _totalJunkSize, value);
        }

        private bool _isScanning;
        public bool IsScanning
        {
            get => _isScanning;
            set => SetProperty(ref _isScanning, value);
        }

        private bool _isCleaning;
        public bool IsCleaning
        {
            get => _isCleaning;
            set => SetProperty(ref _isCleaning, value);
        }

        // ✅ ADD: Drive-specific properties for XAML binding
        private string _cDriveLabel = "C:\\ (System)";
        public string CDriveLabel
        {
            get => _cDriveLabel;
            set => SetProperty(ref _cDriveLabel, value);
        }

        private string _cDriveUsedText = "0 GB";
        public string CDriveUsedText
        {
            get => _cDriveUsedText;
            set => SetProperty(ref _cDriveUsedText, value);
        }

        private string _cDriveTotalText = "0 GB";
        public string CDriveTotalText
        {
            get => _cDriveTotalText;
            set => SetProperty(ref _cDriveTotalText, value);
        }

        private string _cDriveFreeText = "0 GB";
        public string CDriveFreeText
        {
            get => _cDriveFreeText;
            set => SetProperty(ref _cDriveFreeText, value);
        }

        private double _cDriveUsedPercentWidth = 0;
        public double CDriveUsedPercentWidth
        {
            get => _cDriveUsedPercentWidth;
            set => SetProperty(ref _cDriveUsedPercentWidth, value);
        }

        private bool _tempFilesSelected = true;
        public bool TempFilesSelected
        {
            get => _tempFilesSelected;
            set => SetProperty(ref _tempFilesSelected, value);
        }

        private string _tempFilesSizeText = "0 B";
        public string TempFilesSizeText
        {
            get => _tempFilesSizeText;
            set => SetProperty(ref _tempFilesSizeText, value);
        }

        public ObservableCollection<JunkCategory> JunkCategories { get; set; }
        public ObservableCollection<DriveInfo> Drives { get; set; }

        // Commands
        public ICommand ScanCommand { get; }
        public ICommand CleanCommand { get; }
        public ICommand EmptyRecycleBinCommand { get; }
        public ICommand OpenDiskCleanupCommand { get; }
        public ICommand NavigateToLicenseCommand { get; }

        public DiskCleanerViewModel(LicenseViewModel licenseViewModel)
        {
            _licenseViewModel = licenseViewModel;
            _diskCleanerService = new DiskCleanerService();

            JunkCategories = new ObservableCollection<JunkCategory>();
            Drives = new ObservableCollection<DriveInfo>();

            // Initialize commands - ✅ REMOVED CanExecute to always show buttons
            ScanCommand = new RelayCommand(async _ => await ScanForJunk());
            CleanCommand = new RelayCommand(async _ => await CleanJunk());
            EmptyRecycleBinCommand = new RelayCommand(async _ => await EmptyRecycleBin());
            OpenDiskCleanupCommand = new RelayCommand(_ => OpenWindowsDiskCleanup());
            NavigateToLicenseCommand = new RelayCommand(_ => NavigateToLicense());

            // Subscribe to service events
            _diskCleanerService.StatusChanged += (sender, status) =>
            {
                Application.Current.Dispatcher.Invoke(() => StatusMessage = status);
            };

            _diskCleanerService.ProgressChanged += (sender, progress) =>
            {
                Application.Current.Dispatcher.Invoke(() => ScanProgress = progress);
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

            // ✅ SILENT INITIALIZATION - Load drive info only
            LoadDriveInfo();
            StatusMessage = IsPro ? "Ready to scan" : "🔒 PRO license required";
        }

        private async System.Threading.Tasks.Task ScanForJunk()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            IsScanning = true;
            ScanProgress = 0;
            JunkCategories.Clear();

            try
            {
                var results = await _diskCleanerService.ScanJunkFilesAsync();

                long totalSize = 0;
                foreach (var category in results)
                {
                    totalSize += category.Value;
                    JunkCategories.Add(new JunkCategory
                    {
                        Name = category.Key,
                        Size = category.Value,
                        SizeFormatted = DiskCleanerService.FormatSize(category.Value),
                        IsSelected = true
                    });
                }

                TotalJunkSize = DiskCleanerService.FormatSize(totalSize);
                OnPropertyChanged(nameof(TotalJunkSizeText));

                // ✅ Update temp files size (first category)
                if (JunkCategories.Any())
                {
                    TempFilesSizeText = JunkCategories.First().SizeFormatted;
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"⚠️ Scan error: {ex.Message}";
            }
            finally
            {
                IsScanning = false;
            }
        }

        private async System.Threading.Tasks.Task CleanJunk()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            var selectedCategories = JunkCategories
                .Where(c => c.IsSelected)
                .Select(c => c.Name)
                .ToList();

            if (!selectedCategories.Any())
            {
                MessageBox.Show("Please select at least one category to clean.",
                    "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show(
                $"Are you sure you want to delete selected junk files?\n\n" +
                $"This will free up approximately {TotalJunkSize}.",
                "Confirm Cleanup",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            IsCleaning = true;
            ScanProgress = 0;

            try
            {
                var cleanupResult = await _diskCleanerService.CleanJunkFilesAsync(selectedCategories);

                MessageBox.Show(
                    $"✓ Cleanup Complete!\n\n" +
                    $"Files deleted: {cleanupResult.FilesDeleted:N0}\n" +
                    $"Space freed: {DiskCleanerService.FormatSize(cleanupResult.SpaceFreed)}\n\n" +
                    (cleanupResult.Errors.Any() ? $"Warnings: {cleanupResult.Errors.Count}" : "No errors"),
                    "Cleanup Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                await ScanForJunk();
                LoadDriveInfo();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"⚠️ Cleanup error: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsCleaning = false;
            }
        }

        private async System.Threading.Tasks.Task EmptyRecycleBin()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            var result = MessageBox.Show(
                "Are you sure you want to permanently delete all items in the Recycle Bin?",
                "Confirm Empty Recycle Bin",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                await _diskCleanerService.EmptyRecycleBinAsync();
                LoadDriveInfo();
                MessageBox.Show("Recycle Bin emptied successfully!", "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OpenWindowsDiskCleanup()
        {
            if (!IsPro)
            {
                ShowProRequiredMessage();
                return;
            }

            _diskCleanerService.RunWindowsDiskCleanup();
        }

        private void LoadDriveInfo()
        {
            Drives.Clear();
            var driveSpaceInfo = _diskCleanerService.GetDriveSpaceInfo();

            foreach (var drive in driveSpaceInfo.Values)
            {
                Drives.Add(new DriveInfo
                {
                    Name = drive.Name,
                    TotalSize = DiskCleanerService.FormatSize(drive.TotalSize),
                    UsedSpace = DiskCleanerService.FormatSize(drive.UsedSpace),
                    FreeSpace = DiskCleanerService.FormatSize(drive.FreeSpace),
                    UsedPercentage = drive.UsedPercentage,
                    DriveType = drive.DriveType
                });

                // ✅ Update C:\ drive specific bindings for XAML
                if (drive.Name.StartsWith("C:"))
                {
                    CDriveLabel = $"{drive.Name} ({drive.DriveType})";
                    CDriveUsedText = DiskCleanerService.FormatSize(drive.UsedSpace);
                    CDriveTotalText = DiskCleanerService.FormatSize(drive.TotalSize);
                    CDriveFreeText = DiskCleanerService.FormatSize(drive.FreeSpace);
                    CDriveUsedPercentWidth = drive.UsedPercentage * 4; // Scale for progress bar width
                }
            }
        }

        private void ShowProRequiredMessage()
        {
            MessageBox.Show(
                "🔒 Advanced Disk Cleaner is a PRO feature!\n\n" +
                "Upgrade to unlock:\n" +
                "• Deep junk file scanning\n" +
                "• Browser cache cleaning\n" +
                "• Windows Update cleanup\n" +
                "• One-click optimization\n" +
                "• Recycle bin management",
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

    public class JunkCategory : ObservableObject
    {
        public string Name { get; set; }
        public long Size { get; set; }
        public string SizeFormatted { get; set; }

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }

    public class DriveInfo
    {
        public string Name { get; set; }
        public string TotalSize { get; set; }
        public string UsedSpace { get; set; }
        public string FreeSpace { get; set; }
        public double UsedPercentage { get; set; }
        public string DriveType { get; set; }
    }
}
