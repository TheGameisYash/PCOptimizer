using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;

namespace PCOptimizer.Core.Services
{
    /// <summary>
    /// Core update service - platform independent
    /// </summary>
    public class UpdateService : IUpdateService
    {
        private const string UPDATE_URL = "https://yourwebsite.com/updates";
        private const string VERSION_CHECK_URL = "https://api.yourwebsite.com/version";

        /// <summary>
        /// Check if update is available by comparing versions
        /// </summary>
        public async Task<UpdateCheckResult> CheckForUpdatesAsync()
        {
            try
            {
                var currentVersion = GetCurrentVersion();

                // Check server for latest version
                using (var client = new HttpClient())
                {
                    var response = await client.GetStringAsync(VERSION_CHECK_URL);
                    var latestVersion = ParseVersion(response);

                    return new UpdateCheckResult
                    {
                        IsUpdateAvailable = IsNewerVersion(latestVersion, currentVersion),
                        CurrentVersion = currentVersion,
                        LatestVersion = latestVersion,
                        ReleaseNotes = "Bug fixes and performance improvements"
                    };
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Update check failed: {ex.Message}");
                return new UpdateCheckResult
                {
                    IsUpdateAvailable = false,
                    CurrentVersion = GetCurrentVersion(),
                    LatestVersion = GetCurrentVersion()
                };
            }
        }

        /// <summary>
        /// This is implemented by platform-specific service (WPF, Console, etc.)
        /// </summary>
        public virtual Task<bool> DownloadAndInstallUpdateAsync(IProgress<int> progress = null)
        {
            throw new NotImplementedException("Must be implemented by platform-specific service");
        }

        /// <summary>
        /// Get current application version
        /// </summary>
        public string GetCurrentVersion()
        {
            var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
            return $"{version.Major}.{version.Minor}.{version.Build}";
        }

        /// <summary>
        /// Get update server URL
        /// </summary>
        public string GetUpdateUrl()
        {
            return UPDATE_URL;
        }

        /// <summary>
        /// Parse version string from server response
        /// </summary>
        private string ParseVersion(string response)
        {
            // Assume server returns JSON: { "version": "2.0.0" }
            // Simple parsing - you can use JSON deserializer here
            var start = response.IndexOf("\"version\":\"") + 11;
            var end = response.IndexOf("\"", start);
            return response.Substring(start, end - start);
        }

        /// <summary>
        /// Compare version strings
        /// </summary>
        private bool IsNewerVersion(string latest, string current)
        {
            try
            {
                var latestParts = latest.Split('.');
                var currentParts = current.Split('.');

                for (int i = 0; i < Math.Max(latestParts.Length, currentParts.Length); i++)
                {
                    int latestPart = i < latestParts.Length ? int.Parse(latestParts[i]) : 0;
                    int currentPart = i < currentParts.Length ? int.Parse(currentParts[i]) : 0;

                    if (latestPart > currentPart) return true;
                    if (latestPart < currentPart) return false;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
