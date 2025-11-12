using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Win32;

namespace PCOptimizer.App.Services
{
    public class StartupItem
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Location { get; set; }
        public bool IsEnabled { get; set; }
        public string Impact { get; set; } // Low, Medium, High
    }

    public class StartupManagerService
    {
        private readonly string[] _registryPaths = new[]
        {
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run",
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce"
        };

        public List<StartupItem> GetStartupItems()
        {
            var items = new List<StartupItem>();

            // Check Registry
            foreach (var path in _registryPaths)
            {
                try
                {
                    using var key = Registry.CurrentUser.OpenSubKey(path);
                    if (key != null)
                    {
                        foreach (var valueName in key.GetValueNames())
                        {
                            items.Add(new StartupItem
                            {
                                Name = valueName,
                                Path = key.GetValue(valueName)?.ToString(),
                                Location = "Registry",
                                IsEnabled = true,
                                Impact = DetermineImpact(valueName)
                            });
                        }
                    }
                }
                catch { }
            }

            // Check Startup folder
            var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
            try
            {
                foreach (var file in System.IO.Directory.GetFiles(startupFolder))
                {
                    items.Add(new StartupItem
                    {
                        Name = System.IO.Path.GetFileNameWithoutExtension(file),
                        Path = file,
                        Location = "Startup Folder",
                        IsEnabled = true,
                        Impact = "Medium"
                    });
                }
            }
            catch { }

            return items;
        }

        public bool DisableStartupItem(StartupItem item)
        {
            try
            {
                if (item.Location == "Registry")
                {
                    foreach (var path in _registryPaths)
                    {
                        using var key = Registry.CurrentUser.OpenSubKey(path, true);
                        if (key?.GetValue(item.Name) != null)
                        {
                            key.DeleteValue(item.Name);
                            return true;
                        }
                    }
                }
                else if (item.Location == "Startup Folder")
                {
                    System.IO.File.Delete(item.Path);
                    return true;
                }
            }
            catch { }

            return false;
        }

        private string DetermineImpact(string name)
        {
            var highImpact = new[] { "steam", "discord", "spotify", "nvidia", "amd" };
            var mediumImpact = new[] { "update", "helper", "sync" };

            var nameLower = name.ToLower();

            if (highImpact.Any(h => nameLower.Contains(h)))
                return "High";

            if (mediumImpact.Any(m => nameLower.Contains(m)))
                return "Medium";

            return "Low";
        }
    }
}
