using System.Text.Json;
using System.Text.Json.Serialization;

namespace PCOptimizer.Shared.Utils
{
    public static class JsonHelper
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public static string Serialize<T>(T obj) => JsonSerializer.Serialize(obj, Options);

        public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
    }
}
