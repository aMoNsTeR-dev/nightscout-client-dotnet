using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class ServerStatus
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        [JsonPropertyName("apiEnabled")]
        public bool ApiEnabled { get; set; }

        [JsonPropertyName("settings")]
        public ServerSettings? Settings { get; set; }
    }

    public class ServerSettings
    {
        [JsonPropertyName("units")]
        public string Units { get; set; } = "mg/dl";

        [JsonPropertyName("thresholds")]
        public ServerThresholds? Thresholds { get; set; }
    }

    public class ServerThresholds
    {
        [JsonPropertyName("bgHigh")]
        public double BgHigh { get; set; }

        [JsonPropertyName("bgTargetTop")]
        public double BgTargetTop { get; set; }

        [JsonPropertyName("bgTargetBottom")]
        public double BgTargetBottom { get; set; }

        [JsonPropertyName("bgLow")]
        public double BgLow { get; set; }
    }
}
