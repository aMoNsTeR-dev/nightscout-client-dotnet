using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class Treatment
    {
        [JsonPropertyName("_id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("eventType")]
        public string EventType { get; set; } = string.Empty;

        [JsonPropertyName("created_at")]
        public string CreatedAt { get; set; } = string.Empty;

        [JsonPropertyName("mills")]
        public long Mills { get; set; }

        [JsonPropertyName("insulin")]
        public double? Insulin { get; set; }

        [JsonPropertyName("carbs")]
        public double? Carbs { get; set; }

        [JsonPropertyName("duration")]
        public double? Duration { get; set; }

        [JsonPropertyName("notes")]
        public string? Notes { get; set; }

        [JsonPropertyName("enteredBy")]
        public string? EnteredBy { get; set; }
    }
}
