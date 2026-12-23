using NightscoutClientDotNet.Models.Enums;

namespace NightscoutTrayWatcher.Models
{
    internal enum IconTheme
    {
        Dark = 0,
        Light = 1
    }

    internal class Settings
    {
        public string NightscoutUrl { get; set; } = string.Empty;
        public ApiKeyType NightscoutAuthenticationType { get; set; } = ApiKeyType.None;
        public string NightscoutApiKey { get; set; } = string.Empty;
        public double PollingTimerInterval { get; set; } = 60000;
        public string ApiVersion { get; set; } = "3";
        public bool IgnoreSslErrors { get; set; } = false;
        public double LowThreshold { get; set; } = 70;
        public double HighThreshold { get; set; } = 180;
        public int StaleMinutes { get; set; } = 10;
        public GlucoseUnit GlucoseUnit { get; set; } = GlucoseUnit.MgDl;
        public IconTheme IconTheme { get; set; } = IconTheme.Dark;
    }
}
