using System;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class EntryV1 : Entry
    {
        [JsonPropertyName("dateString")]
        public override string DateString
        {
            get { return this.DateTime.ToString("yyyy-MM-ddTHH\\:mm\\:ss.fffzzz"); }
            set { this.DateTime = DateTime.Parse(value); }
        }

        [JsonPropertyName("date")]
        public override ulong Epoch { get; set; }
    }
}
