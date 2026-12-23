using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class EntryV3 : Entry
    {
        [JsonPropertyName("dateString")]
        public override string DateString
        {
            get => _dateString;
            set
            {
                _dateString = value ?? string.Empty;
                if (_epoch == 0 && DateTimeOffset.TryParse(_dateString, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                {
                    DateTime = parsed.UtcDateTime;
                    _epoch = (ulong)parsed.ToUnixTimeMilliseconds();
                }
            }
        }

        [JsonPropertyName("date")]
        public override ulong Epoch
        {
            get => _epoch;
            set
            {
                _epoch = value;
                if (value > 0)
                {
                    DateTime = DateTimeOffset.FromUnixTimeMilliseconds((long)value).UtcDateTime;
                }
            }
        }
    }
}
