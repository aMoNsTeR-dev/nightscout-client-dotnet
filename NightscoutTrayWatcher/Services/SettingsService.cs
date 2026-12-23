using NightscoutTrayWatcher.Models;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace NightscoutTrayWatcher.Services
{
    internal class SettingsService
    {
        private const string SettingsFileName = "appsettings.json";
        private const string DpapiPrefix = "dpapi:";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly string _settingsFilePath;

        public Settings Settings { get; private set; } = new();

        public string SettingsFilePath => _settingsFilePath;

        public SettingsService()
        {
            _settingsFilePath = Path.Combine(FileLogger.AppDataDirectory, SettingsFileName);
        }

        public async Task LoadSettingsAsync()
        {
            Directory.CreateDirectory(FileLogger.AppDataDirectory);

            if (!File.Exists(_settingsFilePath))
            {
                Settings = new Settings();
                await SaveSettingsAsync().ConfigureAwait(false);
                return;
            }

            try
            {
                await using var stream = File.OpenRead(_settingsFilePath);
                Settings? loaded = await JsonSerializer.DeserializeAsync<Settings>(stream, JsonOptions).ConfigureAwait(false);
                Settings = loaded ?? new Settings();
                Settings.NightscoutApiKey = UnprotectSecret(Settings.NightscoutApiKey);
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to load settings; resetting to defaults.", ex);
                Settings = new Settings();
                await SaveSettingsAsync().ConfigureAwait(false);
            }
        }

        public async Task SaveSettingsAsync()
        {
            Directory.CreateDirectory(FileLogger.AppDataDirectory);

            var persisted = new Settings
            {
                NightscoutUrl = Settings.NightscoutUrl,
                NightscoutAuthenticationType = Settings.NightscoutAuthenticationType,
                NightscoutApiKey = ProtectSecret(Settings.NightscoutApiKey),
                PollingTimerInterval = Settings.PollingTimerInterval > 0 ? Settings.PollingTimerInterval : 60000,
                ApiVersion = Settings.ApiVersion,
                IgnoreSslErrors = Settings.IgnoreSslErrors,
                LowThreshold = Settings.LowThreshold,
                HighThreshold = Settings.HighThreshold,
                StaleMinutes = Settings.StaleMinutes,
                GlucoseUnit = Settings.GlucoseUnit,
                IconTheme = Settings.IconTheme
            };

            await using var stream = File.Create(_settingsFilePath);
            await JsonSerializer.SerializeAsync(stream, persisted, JsonOptions).ConfigureAwait(false);
        }

        private static string ProtectSecret(string plainText)
        {
            if (string.IsNullOrEmpty(plainText) || !OperatingSystem.IsWindows())
            {
                return plainText;
            }

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(plainText);
                byte[] protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
                return DpapiPrefix + Convert.ToBase64String(protectedBytes);
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to protect API key with DPAPI; saving without encryption.", ex);
                return plainText;
            }
        }

        private static string UnprotectSecret(string value)
        {
            if (string.IsNullOrEmpty(value) || !value.StartsWith(DpapiPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            if (!OperatingSystem.IsWindows())
            {
                return string.Empty;
            }

            try
            {
                string base64 = value.Substring(DpapiPrefix.Length);
                byte[] protectedBytes = Convert.FromBase64String(base64);
                byte[] plainBytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plainBytes);
            }
            catch (Exception ex)
            {
                FileLogger.Error("Failed to unprotect API key with DPAPI.", ex);
                return string.Empty;
            }
        }
    }
}
