using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using PCOptimizer.License.Utils;

namespace PCOptimizer.License
{
    public class LicenseClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _baseUrl = "https://license-system-pi.vercel.app";

        public LicenseClient()
        {
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(10)
            };

            // ✅ ADD USER-AGENT TO MATCH STARKMENU
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "PCOptimizer/1.0");
        }

        public async Task<(bool success, string message, string licenseKey)> RegisterDeviceAsync(string licenseKey)
        {
            try
            {
                var hwid = HWIDProvider.GetHWID();

                System.Diagnostics.Debug.WriteLine("========== DEVICE REGISTRATION ==========");
                System.Diagnostics.Debug.WriteLine($"License Key: {licenseKey}");
                System.Diagnostics.Debug.WriteLine($"HWID: {hwid}");
                System.Diagnostics.Debug.WriteLine($"HWID Length: {hwid.Length}");
                System.Diagnostics.Debug.WriteLine($"Device Name: {Environment.MachineName}");

                // ✅ MATCH STARKMENU EXACTLY - ONLY 3 FIELDS
                var requestData = new
                {
                    license = licenseKey,
                    hwid = hwid,
                    device_name = Environment.MachineName
                    // ❌ REMOVED device_info field
                };

                var jsonRequest = JsonSerializer.Serialize(requestData, new JsonSerializerOptions { WriteIndented = true });
                System.Diagnostics.Debug.WriteLine("REQUEST PAYLOAD:");
                System.Diagnostics.Debug.WriteLine(jsonRequest);

                var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/register", requestData);
                var jsonString = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine($"HTTP Status Code: {response.StatusCode}");
                System.Diagnostics.Debug.WriteLine("API RESPONSE:");
                System.Diagnostics.Debug.WriteLine(jsonString);

                var result = JsonSerializer.Deserialize<ApiResponse>(jsonString, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (result?.success == true)
                {
                    System.Diagnostics.Debug.WriteLine("✓ Registration successful");
                    System.Diagnostics.Debug.WriteLine("=========================================");
                    return (true, "✓ License activated successfully!", licenseKey);
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"✗ Registration failed: {result?.message}");
                    System.Diagnostics.Debug.WriteLine("=========================================");
                    return (false, result?.message ?? "License activation failed", string.Empty);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"✗ Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack Trace: {ex.StackTrace}");
                System.Diagnostics.Debug.WriteLine("=========================================");
                return (false, $"Error: {ex.Message}", string.Empty);
            }
        }

        public async Task<(bool isValid, string type, string message, string licenseKey, string expiry)> ValidateLicenseAsync()
        {
            try
            {
                var licenseKey = SecureStorage.GetLicenseKey();
                if (string.IsNullOrWhiteSpace(licenseKey))
                {
                    return (false, "free", "No license found", string.Empty, "N/A");
                }

                var hwid = HWIDProvider.GetHWID();

                System.Diagnostics.Debug.WriteLine("========== LICENSE VALIDATION ==========");
                System.Diagnostics.Debug.WriteLine($"License Key: {licenseKey}");
                System.Diagnostics.Debug.WriteLine($"HWID: {hwid}");

                var response = await _httpClient.GetAsync($"{_baseUrl}/api/validate?license={licenseKey}&hwid={hwid}");
                var jsonString = await response.Content.ReadAsStringAsync();

                System.Diagnostics.Debug.WriteLine("API RESPONSE:");
                System.Diagnostics.Debug.WriteLine(jsonString);

                if (!response.IsSuccessStatusCode)
                {
                    return (false, "free", "License validation failed", licenseKey, "N/A");
                }

                var result = JsonSerializer.Deserialize<ValidationResponse>(jsonString, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                var responseCode = result?.code?.ToUpper();
                System.Diagnostics.Debug.WriteLine($"Response Code: {responseCode}");

                if (responseCode == "NOT_REGISTERED")
                {
                    System.Diagnostics.Debug.WriteLine("License not registered - needs device registration");
                    return (false, "free", "Device not registered", licenseKey, "N/A");
                }

                if (responseCode == "HWID_MISMATCH")
                {
                    return (false, "free", "License registered to different device", string.Empty, "N/A");
                }

                if (responseCode == "EXPIRED")
                {
                    SecureStorage.ClearLicenseKey();
                    return (false, "expired", "License has expired", string.Empty, "Expired");
                }

                if (result?.success == true && (responseCode == "VALID" || responseCode == "VALID_CACHED"))
                {
                    // ✅ CHECK data.expiryDate FIRST (LIKE STARKMENU)
                    var expiryFromApi = result?.data?.expiryDate
                        ?? result?.Expiry
                        ?? result?.data?.expiry;

                    System.Diagnostics.Debug.WriteLine($"RAW Expiry from API: '{expiryFromApi}'");
                    System.Diagnostics.Debug.WriteLine($"  - data.expiryDate: '{result?.data?.expiryDate}'");
                    System.Diagnostics.Debug.WriteLine($"  - Expiry: '{result?.Expiry}'");
                    System.Diagnostics.Debug.WriteLine($"  - data.expiry: '{result?.data?.expiry}'");
                    System.Diagnostics.Debug.WriteLine($"  - data.daysRemaining: '{result?.data?.daysRemaining}'");

                    var (expiryDate, isLifetime) = ParseExpiryDate(expiryFromApi, result?.data?.daysRemaining);
                    var expiryText = FormatExpiryDate(expiryDate, isLifetime);
                    var licenseType = DetermineLicenseType(expiryDate, isLifetime);

                    System.Diagnostics.Debug.WriteLine($"Parsed Expiry Date: {expiryDate}");
                    System.Diagnostics.Debug.WriteLine($"Is Lifetime: {isLifetime}");
                    System.Diagnostics.Debug.WriteLine($"Formatted Text: {expiryText}");
                    System.Diagnostics.Debug.WriteLine($"Final License Type: {licenseType}");
                    System.Diagnostics.Debug.WriteLine("=========================================");

                    return (true, licenseType, "✓ License is valid", licenseKey, expiryText);
                }
                else
                {
                    return (false, "free", result?.message ?? "License validation failed", licenseKey, "N/A");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"✗ Validation Exception: {ex.Message}");
                System.Diagnostics.Debug.WriteLine("=========================================");

                var licenseKey = SecureStorage.GetLicenseKey();
                return (false, "free", $"Validation error: {ex.Message}", licenseKey ?? string.Empty, "N/A");
            }
        }

        private (DateTime expiryDate, bool isLifetime) ParseExpiryDate(string? expiryString, string? daysRemaining)
        {
            DateTime expiryDate = DateTime.UtcNow.AddDays(30);
            bool isLifetime = false;

            System.Diagnostics.Debug.WriteLine($"ParseExpiryDate Input: '{expiryString}', daysRemaining: '{daysRemaining}'");

            // Check if expiryDate is "Never" or similar (LIKE STARKMENU)
            if (!string.IsNullOrWhiteSpace(expiryString))
            {
                var lower = expiryString.ToLower().Trim();

                if (lower == "never" || lower.Contains("lifetime") ||
                    lower.Contains("unlimited") || lower.Contains("permanent"))
                {
                    expiryDate = new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);
                    isLifetime = true;
                    System.Diagnostics.Debug.WriteLine("✓ Lifetime detected from expiryDate string");
                    return (expiryDate, isLifetime);
                }

                // Try parsing as Unix timestamp
                if (long.TryParse(expiryString, out long epoch))
                {
                    if (epoch > 10000000000) epoch = epoch / 1000;
                    expiryDate = DateTimeOffset.FromUnixTimeSeconds(epoch).UtcDateTime;

                    if (expiryDate.Year >= 2100)
                    {
                        expiryDate = new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);
                        isLifetime = true;
                    }
                    System.Diagnostics.Debug.WriteLine($"Parsed Unix timestamp: {expiryDate}");
                    return (expiryDate, isLifetime);
                }

                // Try parsing as ISO date
                if (DateTime.TryParse(expiryString, out DateTime parsedDate))
                {
                    expiryDate = parsedDate.ToUniversalTime();

                    if (expiryDate.Year >= 2100)
                    {
                        expiryDate = new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);
                        isLifetime = true;
                    }
                    System.Diagnostics.Debug.WriteLine($"Parsed ISO date: {expiryDate}");
                    return (expiryDate, isLifetime);
                }
            }

            // Check daysRemaining for "Unlimited" (LIKE STARKMENU)
            if (!string.IsNullOrWhiteSpace(daysRemaining))
            {
                var lower = daysRemaining.ToLower().Trim();
                if (lower.Contains("unlimited") || lower.Contains("infinite"))
                {
                    expiryDate = new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);
                    isLifetime = true;
                    System.Diagnostics.Debug.WriteLine("✓ Lifetime detected from daysRemaining");
                    return (expiryDate, isLifetime);
                }
            }

            // If both are null/empty, treat as lifetime
            if (string.IsNullOrWhiteSpace(expiryString) && string.IsNullOrWhiteSpace(daysRemaining))
            {
                expiryDate = new DateTime(9999, 12, 31, 23, 59, 59, DateTimeKind.Utc);
                isLifetime = true;
                System.Diagnostics.Debug.WriteLine("✓ NULL/EMPTY expiry - Setting as LIFETIME");
                return (expiryDate, isLifetime);
            }

            System.Diagnostics.Debug.WriteLine("⚠️ Could not parse expiry - using default 30 days");
            return (expiryDate, isLifetime);
        }

        private string FormatExpiryDate(DateTime expiryDate, bool isLifetime)
        {
            if (isLifetime)
            {
                return "Never (Lifetime)";
            }

            var daysRemaining = (int)(expiryDate - DateTime.UtcNow).TotalDays;

            if (daysRemaining < 0)
            {
                return "Expired";
            }
            else if (daysRemaining == 0)
            {
                return "Expires today";
            }
            else if (daysRemaining == 1)
            {
                return "1 day remaining";
            }
            else if (daysRemaining <= 30)
            {
                return $"{daysRemaining} days remaining";
            }
            else
            {
                return $"{expiryDate:MMMM dd, yyyy} ({daysRemaining} days remaining)";
            }
        }

        private string DetermineLicenseType(DateTime expiryDate, bool isLifetime)
        {
            if (isLifetime)
            {
                return "pro";
            }

            var daysRemaining = (expiryDate - DateTime.UtcNow).TotalDays;

            if (daysRemaining > 0)
            {
                return "pro";
            }
            else
            {
                return "expired";
            }
        }

        public async Task<(bool success, string message)> RequestHwidResetAsync(string licenseKey)
        {
            try
            {
                var hwid = HWIDProvider.GetHWID();
                var requestData = new { license = licenseKey, hwid = hwid, reason = "User requested HWID reset" };

                var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/request-hwid-reset", requestData);
                var jsonString = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<ApiResponse>(jsonString, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (result?.success == true)
                {
                    return (true, "✓ HWID reset request submitted successfully");
                }
                else
                {
                    return (false, result?.message ?? "HWID reset request failed");
                }
            }
            catch (Exception ex)
            {
                return (false, $"Error: {ex.Message}");
            }
        }

        private class ApiResponse
        {
            public bool success { get; set; }
            public string? code { get; set; }
            public string? message { get; set; }
            public object? data { get; set; }
        }

        private class ValidationResponse
        {
            public bool success { get; set; }
            public string? code { get; set; }
            public string? message { get; set; }
            public string? License { get; set; }
            public string? DeviceName { get; set; }
            public string? DeviceInfo { get; set; }
            public string? Expiry { get; set; }
            public string? Ip { get; set; }
            public ValidationData? data { get; set; }
        }

        private class ValidationData
        {
            public string? license { get; set; }
            public string? hwid { get; set; }
            public string? deviceName { get; set; }
            public string? expiry { get; set; }
            public string? expiryDate { get; set; }
            public string? daysRemaining { get; set; }
            public bool cached { get; set; }
            public string? validatedAt { get; set; }
            public string? responseTime { get; set; }
            public string? note { get; set; }
        }
    }
}
