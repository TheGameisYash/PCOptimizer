using System;
using System.Collections.Generic;
using System.ServiceProcess;
using System.Linq;

namespace PCOptimizer.Core.Services
{
    public class WindowsServicesService
    {
        public List<WindowsServiceInfo> GetServices()
        {
            var services = new List<WindowsServiceInfo>();

            try
            {
                var allServices = ServiceController.GetServices();
                foreach (var service in allServices)
                {
                    services.Add(new WindowsServiceInfo
                    {
                        Name = service.ServiceName,
                        DisplayName = service.DisplayName,
                        Status = service.Status.ToString(),
                        StartType = GetStartupType(service.ServiceName)
                    });
                }
            }
            catch { }

            return services.OrderBy(s => s.DisplayName).ToList();
        }

        public bool ChangeServiceStartup(string serviceName, string startType)
        {
            try
            {
                var startMode = startType switch
                {
                    "Automatic" => ServiceStartMode.Automatic,
                    "Manual" => ServiceStartMode.Manual,
                    "Disabled" => ServiceStartMode.Disabled,
                    _ => ServiceStartMode.Manual
                };

                using var sc = new ServiceController(serviceName);
                ChangeStartMode(sc, startMode);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool StopService(string serviceName)
        {
            try
            {
                using var sc = new ServiceController(serviceName);
                if (sc.Status == ServiceControllerStatus.Running)
                {
                    sc.Stop();
                    sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(10));
                    return true;
                }
            }
            catch { }
            return false;
        }

        public bool StartService(string serviceName)
        {
            try
            {
                using var sc = new ServiceController(serviceName);
                if (sc.Status == ServiceControllerStatus.Stopped)
                {
                    sc.Start();
                    sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(10));
                    return true;
                }
            }
            catch { }
            return false;
        }

        private string GetStartupType(string serviceName)
        {
            try
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                    $@"SYSTEM\CurrentControlSet\Services\{serviceName}");

                if (key != null)
                {
                    var startValue = key.GetValue("Start");
                    return startValue switch
                    {
                        2 => "Automatic",
                        3 => "Manual",
                        4 => "Disabled",
                        _ => "Unknown"
                    };
                }
            }
            catch { }
            return "Unknown";
        }

        private void ChangeStartMode(ServiceController svc, ServiceStartMode mode)
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                $@"SYSTEM\CurrentControlSet\Services\{svc.ServiceName}", true);

            if (key != null)
            {
                key.SetValue("Start", mode switch
                {
                    ServiceStartMode.Automatic => 2,
                    ServiceStartMode.Manual => 3,
                    ServiceStartMode.Disabled => 4,
                    _ => 3
                });
            }
        }
    }

    public class WindowsServiceInfo
    {
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StartType { get; set; } = string.Empty;
    }
}
