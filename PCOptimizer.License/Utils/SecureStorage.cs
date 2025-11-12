using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PCOptimizer.License.Utils
{
    public static class SecureStorage
    {
        private static readonly string StoragePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "PCOptimizer", "license.dat");

        public static void SaveLicenseKey(string licenseKey)
        {
            try
            {
                var directory = Path.GetDirectoryName(StoragePath);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory!);
                }

                var encrypted = ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(licenseKey),
                    null,
                    DataProtectionScope.CurrentUser);

                File.WriteAllBytes(StoragePath, encrypted);
            }
            catch { }
        }

        public static string? GetLicenseKey()
        {
            try
            {
                if (!File.Exists(StoragePath))
                    return null;

                var encrypted = File.ReadAllBytes(StoragePath);
                var decrypted = ProtectedData.Unprotect(
                    encrypted,
                    null,
                    DataProtectionScope.CurrentUser);

                return Encoding.UTF8.GetString(decrypted);
            }
            catch
            {
                return null;
            }
        }

        public static void ClearLicenseKey()
        {
            try
            {
                if (File.Exists(StoragePath))
                {
                    File.Delete(StoragePath);
                }
            }
            catch { }
        }

        // Backward compatibility
        public static void SaveToken(string token) => SaveLicenseKey(token);
        public static string? GetToken() => GetLicenseKey();
        public static void ClearToken() => ClearLicenseKey();
    }
}
