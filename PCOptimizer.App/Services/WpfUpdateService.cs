using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using PCOptimizer.Core.Services;
using PCOptimizer.App.Views;
using Squirrel;

namespace PCOptimizer.App.Services
{
    /// <summary>
    /// WPF-specific update service using Squirrel.Windows
    /// </summary>
    public class WpfUpdateService : UpdateService
    {
        /// <summary>
        /// Check for updates and show UI dialog
        /// </summary>
        public async Task CheckForUpdatesWithDialogAsync(bool showNoUpdateMessage = false)
        {
            try
            {
                using (var mgr = new UpdateManager(GetUpdateUrl()))
                {
                    var updateInfo = await mgr.CheckForUpdate();

                    if (updateInfo.ReleasesToApply.Count > 0)
                    {
                        var result = await CheckForUpdatesAsync();

                        var dialogResult = MessageBox.Show(
                            $"🎉 New version available!\n\n" +
                            $"Current: v{result.CurrentVersion}\n" +
                            $"Latest: v{result.LatestVersion}\n\n" +
                            $"Do you want to download and install it now?\n\n" +
                            $"The app will restart after the update.",
                            "Update Available",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Information);

                        if (dialogResult == MessageBoxResult.Yes)
                        {
                            await DownloadAndInstallUpdateAsync();
                        }
                    }
                    else
                    {
                        if (showNoUpdateMessage)
                        {
                            MessageBox.Show(
                                "✅ You're running the latest version!",
                                "No Updates Available",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Update check failed: {ex.Message}");

                if (showNoUpdateMessage)
                {
                    MessageBox.Show(
                        $"⚠️ Unable to check for updates.\n\n{ex.Message}",
                        "Update Check Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
        }

        /// <summary>
        /// Download and install update with progress UI
        /// </summary>
        public override async Task<bool> DownloadAndInstallUpdateAsync(IProgress<int> progress = null)
        {
            try
            {
                UpdateProgressWindow progressWindow = null;

                Application.Current.Dispatcher.Invoke(() =>
                {
                    progressWindow = new UpdateProgressWindow();
                    progressWindow.Show();
                });

                using (var mgr = new UpdateManager(GetUpdateUrl()))
                {
                    await mgr.UpdateApp((percent) =>
                    {
                        Application.Current.Dispatcher.Invoke(() =>
                        {
                            progressWindow?.UpdateProgress(percent);
                            progress?.Report(percent);
                        });
                    });
                }

                Application.Current.Dispatcher.Invoke(() =>
                {
                    progressWindow?.Close();
                });

                MessageBox.Show(
                    "✅ Update installed successfully!\n\n" +
                    "The application will now restart.",
                    "Update Complete",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                UpdateManager.RestartApp();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"⚠️ Update installation failed.\n\n{ex.Message}",
                    "Update Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                return false;
            }
        }

        /// <summary>
        /// Check for updates silently on startup
        /// </summary>
        public async Task CheckForUpdatesOnStartupAsync()
        {
            await Task.Delay(5000); // Wait 5 seconds after app starts
            await CheckForUpdatesWithDialogAsync(showNoUpdateMessage: false);
        }
    }
}
