using System;
using System.Diagnostics;

namespace PCOptimizer.Core.Services
{
    public class NetworkOptimizerService
    {
        public bool FlushDnsCache()
        {
            return RunCommand("ipconfig", "/flushdns");
        }

        public bool ResetWinsock()
        {
            return RunCommand("netsh", "winsock reset");
        }

        public bool ResetTcpIp()
        {
            return RunCommand("netsh", "int ip reset");
        }

        public bool RenewIpAddress()
        {
            RunCommand("ipconfig", "/release");
            System.Threading.Thread.Sleep(1000);
            return RunCommand("ipconfig", "/renew");
        }

        public string GetNetworkInfo()
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "ipconfig",
                    Arguments = "/all",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(startInfo);
                if (process != null)
                {
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    return output;
                }
            }
            catch { }

            return "Unable to retrieve network information";
        }

        private bool RunCommand(string fileName, string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    Verb = "runas" // Run as admin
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
    }
}
