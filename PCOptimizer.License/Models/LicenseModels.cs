using System;

namespace PCOptimizer.License.Models
{
    public class LicenseInfo
    {
        public string LicenseKey { get; set; } = string.Empty;
        public string Type { get; set; } = "free";
        public DateTime? Expiry { get; set; }
        public int MaxMachines { get; set; }
        public bool IsValid { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string License { get; set; } = string.Empty;
        public string Hwid { get; set; } = string.Empty;
        public string DeviceName { get; set; } = string.Empty;
        public string DeviceInfo { get; set; } = string.Empty;
    }

    public class ValidationResponse
    {
        public bool Success { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public LicenseData? Data { get; set; }
    }

    public class LicenseData
    {
        public string Type { get; set; } = "free";
        public DateTime? Expiry { get; set; }
    }
}
