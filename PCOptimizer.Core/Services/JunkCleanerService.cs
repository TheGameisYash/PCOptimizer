using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PCOptimizer.App.Services
{
    public class JunkCleanerService
    {
        public event EventHandler<string> StatusChanged;
        public event EventHandler<long> SizeUpdated;

        private readonly string[] _tempFolders = new[]
        {
            Path.GetTempPath(),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp")
        };

        private readonly string[] _browserCachePaths = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Google", "Chrome", "User Data", "Default", "Cache"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Edge", "User Data", "Default", "Cache"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Mozilla", "Firefox", "Profiles")
        };

        public async Task<long> ScanJunkFilesAsync()
        {
            StatusChanged?.Invoke(this, "🔍 Scanning for junk files...");

            long totalSize = 0;

            await Task.Run(() =>
            {
                // Scan temp folders
                foreach (var folder in _tempFolders)
                {
                    totalSize += GetDirectorySize(folder);
                }

                // Scan browser cache
                foreach (var path in _browserCachePaths)
                {
                    totalSize += GetDirectorySize(path);
                }

                // Windows prefetch
                totalSize += GetDirectorySize(@"C:\Windows\Prefetch");

                // Thumbnails
                totalSize += GetDirectorySize(Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Windows", "Explorer"));
            });

            SizeUpdated?.Invoke(this, totalSize);
            StatusChanged?.Invoke(this, $"✓ Found {FormatSize(totalSize)} of junk files");

            return totalSize;
        }

        public async Task<(int filesDeleted, long spaceCleaned)> CleanJunkFilesAsync()
        {
            StatusChanged?.Invoke(this, "🧹 Cleaning junk files...");

            int filesDeleted = 0;
            long spaceCleaned = 0;

            await Task.Run(() =>
            {
                // Clean temp folders
                foreach (var folder in _tempFolders)
                {
                    var (deleted, size) = DeleteDirectoryContents(folder);
                    filesDeleted += deleted;
                    spaceCleaned += size;
                }

                // Clean browser cache
                foreach (var path in _browserCachePaths)
                {
                    var (deleted, size) = DeleteDirectoryContents(path);
                    filesDeleted += deleted;
                    spaceCleaned += size;
                }

                // Clean Windows prefetch
                var prefetch = DeleteDirectoryContents(@"C:\Windows\Prefetch");
                filesDeleted += prefetch.deleted;
                spaceCleaned += prefetch.size;
            });

            StatusChanged?.Invoke(this, $"✓ Cleaned {filesDeleted} files ({FormatSize(spaceCleaned)})");

            return (filesDeleted, spaceCleaned);
        }

        private long GetDirectorySize(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return 0;

                return new DirectoryInfo(path)
                    .EnumerateFiles("*", SearchOption.AllDirectories)
                    .Sum(file => file.Length);
            }
            catch
            {
                return 0;
            }
        }

        private (int deleted, long size) DeleteDirectoryContents(string path)
        {
            int deleted = 0;
            long size = 0;

            try
            {
                if (!Directory.Exists(path))
                    return (0, 0);

                var directory = new DirectoryInfo(path);

                foreach (var file in directory.GetFiles("*", SearchOption.AllDirectories))
                {
                    try
                    {
                        size += file.Length;
                        file.Delete();
                        deleted++;
                    }
                    catch { }
                }
            }
            catch { }

            return (deleted, size);
        }

        private string FormatSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;

            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }

            return $"{len:0.##} {sizes[order]}";
        }
    }
}
