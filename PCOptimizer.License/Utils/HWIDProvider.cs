using System;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace PCOptimizer.License.Utils
{
    public static class HWIDProvider
    {
        public static string GetHWID()
        {
            try
            {
                string cpuId = GetProcessorId();
                string biosId = GetBiosId();
                string diskId = GetDiskId();

                string combined = $"{cpuId}{biosId}{diskId}";
                string hash = ComputeSHA256Hash(combined);

                // Format as: XXXX-XXXX-XXXX-XXXX-XXXX (like Windows product key)
                return FormatHWID(hash.Substring(0, 20).ToUpper());
            }
            catch
            {
                return "UNKNOWN-HWID-ERROR-0000-0000";
            }
        }

        private static string FormatHWID(string hwid)
        {
            // Format: 3D99-BB9A-048B-49F6-803C
            if (hwid.Length >= 20)
            {
                return $"{hwid.Substring(0, 4)}-{hwid.Substring(4, 4)}-{hwid.Substring(8, 4)}-{hwid.Substring(12, 4)}-{hwid.Substring(16, 4)}";
            }
            return hwid;
        }

        private static string GetProcessorId()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor");
                foreach (ManagementObject mo in searcher.Get())
                {
                    return mo["ProcessorId"]?.ToString() ?? "CPU000";
                }
            }
            catch { }
            return "CPU000";
        }

        private static string GetBiosId()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS");
                foreach (ManagementObject mo in searcher.Get())
                {
                    return mo["SerialNumber"]?.ToString() ?? "BIOS000";
                }
            }
            catch { }
            return "BIOS000";
        }

        private static string GetDiskId()
        {
            try
            {
                using var searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_DiskDrive");
                foreach (ManagementObject mo in searcher.Get())
                {
                    return mo["SerialNumber"]?.ToString() ?? "DISK000";
                }
            }
            catch { }
            return "DISK000";
        }

        private static string ComputeSHA256Hash(string input)
        {
            using var sha256 = SHA256.Create();
            byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
            var builder = new StringBuilder();
            foreach (byte b in bytes)
            {
                builder.Append(b.ToString("x2"));
            }
            return builder.ToString();
        }
    }
}
