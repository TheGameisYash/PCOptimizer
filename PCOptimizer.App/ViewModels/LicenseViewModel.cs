using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using PCOptimizer.License;
using PCOptimizer.License.Utils;
using PCOptimizer.Shared.Helpers;

namespace PCOptimizer.App.ViewModels
{
    public class LicenseViewModel : ObservableObject
    {
        private readonly LicenseClient _licenseClient;
        private string _licenseKey = string.Empty;
        private string _currentLicenseKey = "Not Activated";
        private string _statusMessage = "Enter your license key to activate Pro features";
        private bool _isPro;
        private string _hwid = "Loading...";
        private string _licenseType = "FREE";
        private string _licenseExpiry = "N/A";
        private string _deviceName = Environment.MachineName;
        private bool _isActivated = false;

        public string LicenseKey
        {
            get => _licenseKey;
            set => SetProperty(ref _licenseKey, value);
        }

        public string CurrentLicenseKey
        {
            get => _currentLicenseKey;
            set => SetProperty(ref _currentLicenseKey, value);
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set => SetProperty(ref _statusMessage, value);
        }

        // ============================
        // Backing field for IsPro (kept)
        // ============================
        public bool IsPro
        {
            get => _isPro;
            set
            {
                if (SetProperty(ref _isPro, value))
                {
                    // Notify all dependent computed properties (new names)
                    OnPropertyChanged(nameof(CanUseGameBooster));
                    OnPropertyChanged(nameof(CanUseMemoryOptimizer));
                    OnPropertyChanged(nameof(CanUseDiskCleaner));
                    OnPropertyChanged(nameof(CanUseStartupManager));
                    OnPropertyChanged(nameof(CanUseNetworkOptimizer));
                    OnPropertyChanged(nameof(ShowProBadge));
                    OnPropertyChanged(nameof(ShowUpgradePrompt));
                    OnPropertyChanged(nameof(ProFeatureVisibility));
                    OnPropertyChanged(nameof(UpgradePromptVisibility));
                    OnPropertyChanged(nameof(ProBadgeVisibility));
                }
            }
        }

        public string Hwid
        {
            get => _hwid;
            set => SetProperty(ref _hwid, value);
        }

        public string LicenseType
        {
            get => _licenseType;
            set => SetProperty(ref _licenseType, value);
        }

        public string LicenseExpiry
        {
            get => _licenseExpiry;
            set => SetProperty(ref _licenseExpiry, value);
        }

        public string DeviceName
        {
            get => _deviceName;
            set => SetProperty(ref _deviceName, value);
        }

        public bool IsActivated
        {
            get => _isActivated;
            set => SetProperty(ref _isActivated, value);
        }

        // ========================================
        // ✅ NEW FEATURE GATING PROPERTIES
        // ========================================

        /// <summary>
        /// Controls if Game Booster features are accessible
        /// </summary>
        public bool CanUseGameBooster => IsPro;

        /// <summary>
        /// Controls if Memory Optimizer features are accessible
        /// </summary>
        public bool CanUseMemoryOptimizer => IsPro;

        /// <summary>
        /// Controls if Disk Cleaner advanced features are accessible
        /// </summary>
        public bool CanUseDiskCleaner => IsPro;

        /// <summary>
        /// Controls if Startup Manager is accessible
        /// </summary>
        public bool CanUseStartupManager => IsPro;

        /// <summary>
        /// Controls if Network Optimizer is accessible
        /// </summary>
        public bool CanUseNetworkOptimizer => IsPro;

        /// <summary>
        /// Shows PRO badge on features
        /// </summary>
        public bool ShowProBadge => IsPro;

        /// <summary>
        /// Shows upgrade prompt for free users
        /// </summary>
        public bool ShowUpgradePrompt => !IsPro;

        // ========================================
        // ✅ VISIBILITY PROPERTIES FOR UI BINDINGS
        // ========================================
        public Visibility ProFeatureVisibility => IsPro ? Visibility.Visible : Visibility.Collapsed;
        public Visibility UpgradePromptVisibility => IsPro ? Visibility.Collapsed : Visibility.Visible;
        public Visibility ProBadgeVisibility => IsPro ? Visibility.Visible : Visibility.Collapsed;

        // ============================
        // Commands
        // ============================
        public ICommand ActivateCommand { get; }
        public ICommand ValidateCommand { get; }
        public ICommand ResetHwidCommand { get; }
        public ICommand CopyHwidCommand { get; }

        public LicenseViewModel()
        {
            _licenseClient = new LicenseClient();
            ActivateCommand = new RelayCommand(async _ => await ExecuteActivate());
            ValidateCommand = new RelayCommand(async _ => await ExecuteValidate());
            ResetHwidCommand = new RelayCommand(async _ => await ExecuteResetHwid());
            CopyHwidCommand = new RelayCommand(_ => ExecuteCopyHwid());

            LoadHwid();

            StatusMessage = "Validating license...";
            _ = Task.Run(async () => await ExecuteValidate());
        }

        private void LoadHwid()
        {
            Hwid = HWIDProvider.GetHWID();
        }

        private async Task ExecuteActivate()
        {
            if (string.IsNullOrWhiteSpace(LicenseKey))
            {
                StatusMessage = "Please enter a license key";
                return;
            }

            StatusMessage = "Validating license...";
            System.Diagnostics.Debug.WriteLine("========== LICENSE ACTIVATION ==========");
            System.Diagnostics.Debug.WriteLine($"Step 1: Attempting validation with key: {LicenseKey}");

            try
            {
                // ✅ CHECK IF ANOTHER LICENSE IS ALREADY ACTIVE
                var existingLicense = SecureStorage.GetLicenseKey();
                if (!string.IsNullOrWhiteSpace(existingLicense) && existingLicense != LicenseKey)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Another license is active: {existingLicense}");

                    var result = MessageBox.Show(
                        $"This device is already activated with license:\n\n{existingLicense}\n\n" +
                        "Do you want to deactivate it and activate the new license?",
                        "License Already Active",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result == MessageBoxResult.No)
                    {
                        StatusMessage = "Activation cancelled";
                        System.Diagnostics.Debug.WriteLine("User cancelled activation");
                        System.Diagnostics.Debug.WriteLine("=========================================");
                        return;
                    }

                    // User chose to replace - deactivate old license first
                    System.Diagnostics.Debug.WriteLine("User chose to replace existing license");
                    StatusMessage = "Deactivating old license...";

                    var (resetSuccess, resetMessage) = await _licenseClient.RequestHwidResetAsync(existingLicense);
                    if (!resetSuccess)
                    {
                        System.Diagnostics.Debug.WriteLine($"Warning: HWID reset failed: {resetMessage}");
                        // Continue anyway - clear local storage
                    }

                    SecureStorage.ClearLicenseKey();
                    System.Diagnostics.Debug.WriteLine("Old license cleared from storage");
                }

                // ✅ SAVE THE NEW LICENSE KEY
                SecureStorage.SaveLicenseKey(LicenseKey);
                System.Diagnostics.Debug.WriteLine("✓ New license key saved to storage");

                var hwid = HWIDProvider.GetHWID();

                // Step 1: Try to validate first
                var (isValid, type, message, key, expiry) = await _licenseClient.ValidateLicenseAsync();

                if (!isValid || string.IsNullOrWhiteSpace(key))
                {
                    System.Diagnostics.Debug.WriteLine("Step 2: Not registered - registering device...");
                    StatusMessage = "Registering device...";

                    // Step 2: Register the device
                    var (regSuccess, regMessage, regKey) = await _licenseClient.RegisterDeviceAsync(LicenseKey);

                    if (regSuccess)
                    {
                        System.Diagnostics.Debug.WriteLine("Step 3: Registration successful - validating again...");
                        StatusMessage = "Finalizing activation...";

                        // Step 3: Validate again after registration
                        await Task.Delay(500);
                        await ExecuteValidate();
                    }
                    else
                    {
                        // Check if it's HWID_ALREADY_REGISTERED error
                        if (regMessage.Contains("already registered to another license"))
                        {
                            System.Diagnostics.Debug.WriteLine("⚠️ HWID conflict detected");

                            var confirmResult = MessageBox.Show(
                                "This device is already registered to another license.\n\n" +
                                "This can happen if:\n" +
                                "• You previously used a different license key\n" +
                                "• The license is being used on another device\n\n" +
                                "Contact support to reset your HWID if needed.",
                                "Device Already Registered",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }

                        StatusMessage = regMessage;
                        System.Diagnostics.Debug.WriteLine($"Registration failed: {regMessage}");

                        // ✅ CLEAR THE SAVED KEY IF REGISTRATION FAILS
                        SecureStorage.ClearLicenseKey();
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine("Already valid - using existing license");
                    StatusMessage = message;

                    // ✅ UPDATE UI WITH VALIDATED INFO
                    IsPro = type.ToLower() == "pro";
                    LicenseType = type.ToUpper();
                    IsActivated = true;
                    CurrentLicenseKey = key;
                    LicenseExpiry = expiry;
                }

                System.Diagnostics.Debug.WriteLine("=========================================");
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"Activation error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine("=========================================");

                // ✅ CLEAR THE SAVED KEY ON ERROR
                SecureStorage.ClearLicenseKey();
            }
        }

        private async Task ExecuteValidate()
        {
            var (isValid, type, message, key, expiry) = await _licenseClient.ValidateLicenseAsync();

            IsPro = type.ToLower() == "pro";
            LicenseType = type.ToUpper();
            IsActivated = isValid && !string.IsNullOrWhiteSpace(key);

            if (isValid && !string.IsNullOrWhiteSpace(key))
            {
                CurrentLicenseKey = key;
                StatusMessage = $"✓ License validated successfully. Status: {type.ToUpper()}";
                LicenseExpiry = expiry;
            }
            else
            {
                CurrentLicenseKey = "Not Activated";
                StatusMessage = message;
                LicenseExpiry = "N/A";
            }
        }

        private async Task ExecuteResetHwid()
        {
            if (string.IsNullOrWhiteSpace(CurrentLicenseKey) || CurrentLicenseKey == "Not Activated")
            {
                StatusMessage = "No active license to reset";
                return;
            }

            var result = MessageBox.Show(
                "Are you sure you want to request HWID reset?\n\n" +
                "This will deactivate your license on this device.\n" +
                "You may need admin approval to reactivate.",
                "Confirm HWID Reset",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                StatusMessage = "Reset cancelled";
                return;
            }

            StatusMessage = "Requesting HWID reset...";
            var (success, message) = await _licenseClient.RequestHwidResetAsync(CurrentLicenseKey);
            StatusMessage = message;

            if (success)
            {
                SecureStorage.ClearLicenseKey();
                IsPro = false;
                LicenseType = "FREE";
                LicenseExpiry = "N/A";
                LicenseKey = string.Empty;
                CurrentLicenseKey = "Not Activated";
                IsActivated = false;

                MessageBox.Show(
                    "HWID reset request submitted successfully!\n\n" +
                    "Your license has been deactivated on this device.",
                    "Reset Successful",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void ExecuteCopyHwid()
        {
            try
            {
                System.Windows.Clipboard.SetText(Hwid);
                StatusMessage = "✓ HWID copied to clipboard";
            }
            catch
            {
                StatusMessage = "✗ Failed to copy HWID";
            }
        }
    }
}
