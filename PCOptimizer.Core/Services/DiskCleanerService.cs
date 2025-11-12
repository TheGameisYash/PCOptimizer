using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Threading.Tasks;

namespace PCOptimizer.Core.Services
{
    public class JunkFileInfo
    {
        public string Path { get; set; }
        public string Category { get; set; }
        public long Size { get; set; }
        public DateTime LastAccessed { get; set; }
    }

    public class CleanupResult
    {
        public int FilesDeleted { get; set; }
        public long SpaceFreed { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class DiskCleanerService
    {
        public event EventHandler<string> StatusChanged;
        public event EventHandler<int> ProgressChanged;

        private readonly Dictionary<string, string[]> _cleanupCategories = new Dictionary<string, string[]>
        {
            ["Temporary Files"] = new[]
            {
                Path.GetTempPath(),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp")
            },
            ["Browser Cache"] = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Google", "Chrome", "User Data", "Default", "Cache"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Google", "Chrome", "User Data", "Default", "Code Cache"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Edge", "User Data", "Default", "Cache"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Mozilla", "Firefox", "Profiles")
            },
            ["Windows Update"] = new[]
            {
                @"C:\Windows\SoftwareDistribution\Download",
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Logs")
            },
            ["Recycle Bin"] = new[]
            {
                @"C:\$Recycle.Bin"
            },
            ["Thumbnails"] = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Windows", "Explorer")
            },
            ["Error Reports"] = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Windows", "WER"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "Microsoft", "Windows", "WER")
            },
            ["Prefetch"] = new[]
            {
                @"C:\Windows\Prefetch"
            }
        };

        /// <summary>
        /// Scan for junk files and calculate total size
        /// </summary>
        public async Task<Dictionary<string, long>> ScanJunkFilesAsync()
        {
            var results = new Dictionary<string, long>();
            int totalCategories = _cleanupCategories.Count;
            int currentCategory = 0;

            StatusChanged?.Invoke(this, "🔍 Starting disk scan...");

            await Task.Run(() =>
            {
                foreach (var category in _cleanupCategories)
                {
                    currentCategory++;
                    StatusChanged?.Invoke(this, $"Scanning: {category.Key}...");
                    ProgressChanged?.Invoke(this, (currentCategory * 100) / totalCategories);

                    long categorySize = 0;
                    foreach (var path in category.Value)
                    {
                        categorySize += GetDirectorySize(path);
                    }
                    results[category.Key] = categorySize;
                }
            });

            var totalSize = results.Values.Sum();
            StatusChanged?.Invoke(this, $"✓ Scan complete: {FormatSize(totalSize)} found");
            ProgressChanged?.Invoke(this, 100);

            return results;
        }

        /// <summary>
        /// Clean junk files from all categories
        /// </summary>
        public async Task<CleanupResult> CleanJunkFilesAsync(List<string> selectedCategories = null)
        {
            var result = new CleanupResult();
            selectedCategories = selectedCategories ?? _cleanupCategories.Keys.ToList();

            int totalCategories = selectedCategories.Count;
            int currentCategory = 0;

            StatusChanged?.Invoke(this, "🧹 Starting cleanup...");

            await Task.Run(() =>
            {
                foreach (var categoryName in selectedCategories)
                {
                    if (!_cleanupCategories.ContainsKey(categoryName))
                        continue;

                    currentCategory++;
                    StatusChanged?.Invoke(this, $"Cleaning: {categoryName}...");
                    ProgressChanged?.Invoke(this, (currentCategory * 100) / totalCategories);

                    foreach (var path in _cleanupCategories[categoryName])
                    {
                        try
                        {
                            var (deleted, size) = DeleteDirectoryContents(path);
                            result.FilesDeleted += deleted;
                            result.SpaceFreed += size;
                        }
                        catch (Exception ex)
                        {
                            result.Errors.Add($"{categoryName}: {ex.Message}");
                        }
                    }
                }
            });

            StatusChanged?.Invoke(this,
                $"✓ Cleanup complete: {result.FilesDeleted} files deleted, {FormatSize(result.SpaceFreed)} freed");
            ProgressChanged?.Invoke(this, 100);

            return result;
        }

        /// <summary>
        /// Empty Windows Recycle Bin
        /// </summary>
        public async Task<bool> EmptyRecycleBinAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    StatusChanged?.Invoke(this, "🗑️ Emptying Recycle Bin...");

                    var process = new Process
                    {
                        StartInfo = new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = "/c rd /s /q C:\\$Recycle.Bin",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        }
                    };
                    process.Start();
                    process.WaitForExit();

                    StatusChanged?.Invoke(this, "✓ Recycle Bin emptied");
                    return true;
                }
                catch (Exception ex)
                {
                    StatusChanged?.Invoke(this, $"⚠️ Error: {ex.Message}");
                    return false;
                }
            });
        }

        /// <summary>
        /// Run Windows Disk Cleanup utility
        /// </summary>
        public void RunWindowsDiskCleanup()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cleanmgr.exe",
                    UseShellExecute = true
                });
                StatusChanged?.Invoke(this, "✓ Windows Disk Cleanup launched");
            }
            catch (Exception ex)
            {
                StatusChanged?.Invoke(this, $"⚠️ Error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get disk space information
        /// </summary>
        public Dictionary<string, DriveSpaceInfo> GetDriveSpaceInfo()
        {
            var driveInfo = new Dictionary<string, DriveSpaceInfo>();

            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.IsReady)
                {
                    driveInfo[drive.Name] = new DriveSpaceInfo
                    {
                        Name = drive.Name,
                        TotalSize = drive.TotalSize,
                        FreeSpace = drive.AvailableFreeSpace,
                        UsedSpace = drive.TotalSize - drive.AvailableFreeSpace,
                        DriveType = drive.DriveType.ToString()
                    };
                }
            }

            return driveInfo;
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
                    catch
                    {
                        // Skip files that can't be deleted
                    }
                }

                // Try to delete empty subdirectories
                foreach (var dir in directory.GetDirectories("*", SearchOption.AllDirectories))
                {
                    try
                    {
                        if (!dir.EnumerateFileSystemInfos().Any())
                        {
                            dir.Delete();
                        }
                    }
                    catch { }
                }
            }
            catch { }

            return (deleted, size);
        }

        public static string FormatSize(long bytes)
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

    public class DriveSpaceInfo
    {
        public string Name { get; set; }
        public long TotalSize { get; set; }
        public long FreeSpace { get; set; }
        public long UsedSpace { get; set; }
        public string DriveType { get; set; }

        public double UsedPercentage => (double)UsedSpace / TotalSize * 100;
    }
}
