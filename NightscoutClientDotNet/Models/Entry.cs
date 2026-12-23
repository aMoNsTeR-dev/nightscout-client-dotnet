using NightscoutClientDotNet.Models.Enums;
using System;
using System.Globalization;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public abstract class Entry
    {
        protected ulong _epoch;
        protected string _dateString = string.Empty;

        [JsonPropertyName("_id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("device")]
        public string Device { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonIgnore]
        public DateTime DateTime { get; set; }

        [JsonIgnore]
        public DateTimeOffset TimestampUtc
        {
            get
            {
                if (_epoch > 0)
                {
                    return DateTimeOffset.FromUnixTimeMilliseconds((long)_epoch);
                }

                if (!string.IsNullOrEmpty(_dateString) &&
                    DateTimeOffset.TryParse(_dateString, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset parsed))
                {
                    return parsed;
                }

                if (DateTime != default)
                {
                    return DateTime.Kind == DateTimeKind.Utc
                        ? new DateTimeOffset(DateTime, TimeSpan.Zero)
                        : new DateTimeOffset(DateTime).ToUniversalTime();
                }

                return DateTimeOffset.MinValue;
            }
        }

        [JsonPropertyName("dateString")]
        public virtual string DateString
        {
            get => _dateString;
            set => _dateString = value ?? string.Empty;
        }

        [JsonPropertyName("date")]
        public virtual ulong Epoch
        {
            get => _epoch;
            set => _epoch = value;
        }

        [JsonPropertyName("sgv")]
        public double Sgv { get; set; }

        [JsonPropertyName("delta")]
        public double Delta { get; set; }

        [JsonPropertyName("direction")]
        public string Direction { get; set; } = string.Empty;

        [JsonPropertyName("filtered")]
        public double Filtered { get; set; }

        [JsonPropertyName("unfiltered")]
        public double Unfiltered { get; set; }

        [JsonPropertyName("rssi")]
        public int Rssi { get; set; }

        [JsonPropertyName("noise")]
        public double Noise { get; set; }

        [JsonIgnore]
        public DateTime SystemTime { get; set; }

        [JsonPropertyName("sysTime")]
        public string SysTime
        {
            get => SystemTime.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffzzz", CultureInfo.InvariantCulture);
            set
            {
                if (DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed))
                {
                    SystemTime = parsed.UtcDateTime;
                }
            }
        }

        [JsonPropertyName("utcOffset")]
        public int UtcOffset { get; set; }

        [JsonIgnore]
        public TrendDirection TrendDirection => TrendDirectionExtensions.Parse(Direction);

        [JsonIgnore]
        public string Arrow => TrendDirection.ToArrow();

        [JsonIgnore]
        public int MinutesAgo
        {
            get
            {
                DateTimeOffset timestampUtc = TimestampUtc;
                if (timestampUtc == DateTimeOffset.MinValue)
                {
                    return 0;
                }

                return (int)(DateTimeOffset.UtcNow - timestampUtc).TotalMinutes;
            }
        }

        public override string ToString() => ToString(GlucoseUnit.MgDl);

        public string ToString(GlucoseUnit unit)
        {
            if (unit == GlucoseUnit.MmolL)
            {
                double sgvMmol = GlucoseConverter.MgDlToMmolL(Sgv);
                double deltaMmol = Math.Round(Delta / 18.0182, 1, MidpointRounding.AwayFromZero);
                return string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:0.0} {1} ({2:+0.0;-0.0;0.0} mmol/L, {3} min. ago)",
                    sgvMmol,
                    Arrow,
                    deltaMmol,
                    MinutesAgo);
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                "{0} {1} ({2:+0.#;-0.#;0} mg/dl, {3} min. ago)",
                Sgv,
                Arrow,
                Math.Round(Delta, 1),
                MinutesAgo);
        }
    }
}
