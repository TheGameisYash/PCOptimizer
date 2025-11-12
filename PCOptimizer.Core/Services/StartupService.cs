using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Win32;

namespace PCOptimizer.Core.Services
{
    public class StartupService
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunOnceKey = @"Software\Microsoft\Windows\CurrentVersion\RunOnce";
        private readonly string _startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);

        public List<StartupItem> GetStartupEntries()
        {
            var entries = new List<StartupItem>();

            // Registry HKCU\Run
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
                if (key != null)
                {
                    foreach (var name in key.GetValueNames())
                    {
                        entries.Add(new StartupItem
                        {
                            Name = name,
                            Path = key.GetValue(name)?.ToString() ?? "",
                            Location = "Registry (HKCU)",
                            IsEnabled = true
                        });
                    }
                }
            }
            catch { }

            // Registry HKLM\Run
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(RunKey, false);
                if (key != null)
                {
                    foreach (var name in key.GetValueNames())
                    {
                        entries.Add(new StartupItem
                        {
                            Name = name,
                            Path = key.GetValue(name)?.ToString() ?? "",
                            Location = "Registry (HKLM)",
                            IsEnabled = true
                        });
                    }
                }
            }
            catch { }

            // Startup Folder
            try
            {
                foreach (var file in Directory.GetFiles(_startupFolder))
                {
                    entries.Add(new StartupItem
                    {
                        Name = Path.GetFileNameWithoutExtension(file),
                        Path = file,
                        Location = "Startup Folder",
                        IsEnabled = true
                    });
                }
            }
            catch { }

            return entries;
        }

        public bool DisableStartupEntry(StartupItem item)
        {
            try
            {
                if (item.Location.Contains("HKCU"))
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                    key?.DeleteValue(item.Name, false);
                    return true;
                }
                else if (item.Location.Contains("HKLM"))
                {
                    using var key = Registry.LocalMachine.OpenSubKey(RunKey, true);
                    key?.DeleteValue(item.Name, false);
                    return true;
                }
                else if (item.Location.Contains("Startup Folder"))
                {
                    File.Delete(item.Path);
                    return true;
                }
            }
            catch { }
            return false;
        }

        public bool EnableStartupEntry(StartupItem item)
        {
            try
            {
                if (item.Location.Contains("HKCU"))
                {
                    using var key = Registry.CurrentUser.OpenSubKey(RunKey, true);
                    key?.SetValue(item.Name, item.Path);
                    return true;
                }
            }
            catch { }
            return false;
        }
    }

    public class StartupItem
    {
        public string Name { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
    }
}
