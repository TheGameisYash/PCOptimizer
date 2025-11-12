using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace PCOptimizer.Core.Services
{
    public class PowerManagerService
    {
        public List<PowerPlan> GetPowerPlans()
        {
            var plans = new List<PowerPlan>();

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = "/list",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process != null)
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    foreach (var line in output.Split('\n'))
                    {
                        if (line.Contains("Power Scheme GUID:"))
                        {
                            var parts = line.Split(new[] { ':' }, 3);
                            if (parts.Length >= 3)
                            {
                                var guid = parts[1].Trim().Split(' ')[0];
                                var name = parts[2].Trim().TrimStart('(').TrimEnd(')');
                                var isActive = line.Contains("*");

                                plans.Add(new PowerPlan
                                {
                                    Guid = guid,
                                    Name = name,
                                    IsActive = isActive
                                });
                            }
                        }
                    }
                }
            }
            catch { }

            return plans;
        }

        public bool SetActivePowerPlan(string guid)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "powercfg.exe",
                    Arguments = $"/setactive {guid}",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                process?.WaitForExit();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public PowerPlan? GetActivePowerPlan()
        {
            return GetPowerPlans().FirstOrDefault(p => p.IsActive);
        }
    }

    public class PowerPlan
    {
        public string Guid { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}
