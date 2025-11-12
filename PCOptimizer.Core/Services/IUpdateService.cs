using System;
using System.Threading.Tasks;

namespace PCOptimizer.Core.Services
{
    public interface IUpdateService
    {
        /// <summary>
        /// Check for updates
        /// </summary>
        Task<UpdateCheckResult> CheckForUpdatesAsync();

        /// <summary>
        /// Download and install update
        /// </summary>
        Task<bool> DownloadAndInstallUpdateAsync(IProgress<int> progress = null);

        /// <summary>
        /// Get current application version
        /// </summary>
        string GetCurrentVersion();

        /// <summary>
        /// Get update URL
        /// </summary>
        string GetUpdateUrl();
    }

    public class UpdateCheckResult
    {
        public bool IsUpdateAvailable { get; set; }
        public string CurrentVersion { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseNotes { get; set; }
        public long DownloadSize { get; set; }
    }
}
