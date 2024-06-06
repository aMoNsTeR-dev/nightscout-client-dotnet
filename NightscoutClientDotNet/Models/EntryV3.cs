using System;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    public class EntryV3 : Entry
    {
        [JsonPropertyName("dateString")]
        public override string DateString { get; set; }

        [JsonPropertyName("date")]
        public override ulong Epoch
        {
            get {  return _epoch; }
            set 
            { 
                _epoch = value;
                this.DateTime = DateTimeOffset.FromUnixTimeMilliseconds((long)value).DateTime; 
            }
        }
    }
}
