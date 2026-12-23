using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class EntryV1 : Entry
    {
        [JsonPropertyName("dateString")]
        public override string DateString
        {
            get => !string.IsNullOrEmpty(_dateString)
                ? _dateString
                : DateTime.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffzzz", CultureInfo.InvariantCulture);
            set
            {
                _dateString = value ?? string.Empty;
                if (DateTimeOffset.TryParse(_dateString, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                {
                    DateTime = parsed.UtcDateTime;
                    if (_epoch == 0)
                    {
                        _epoch = (ulong)parsed.ToUnixTimeMilliseconds();
                    }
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
