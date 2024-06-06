using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    internal class AuthenticationResponse
    {
        [JsonPropertyName("token")]
        public string? Token { get; set; }

        [JsonPropertyName("sub")]
        public string? Sub { get; set; }

        [JsonPropertyName("iat")]
        public uint Iat { get; set; }

        [JsonPropertyName("exp")]
        public uint Exp { get; set; }
    }
}
