using NightscoutClientDotNet.Models.Enums;
using System;

namespace NightscoutClientDotNet.Models
{
    public class NightscoutClientOptions
    {
        public string BaseAddress { get; set; } = string.Empty;

        public ApiKeyType AuthenticationType { get; set; } = ApiKeyType.None;

        public string ApiKey { get; set; } = string.Empty;

        public bool HashApiSecret { get; set; } = true;

        public bool IgnoreSslErrors { get; set; } = false;

        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    }
}
