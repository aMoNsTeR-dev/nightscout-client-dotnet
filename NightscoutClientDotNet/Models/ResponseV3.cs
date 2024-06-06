using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    internal class ResponseV3<T>
    {
        [JsonPropertyName("status")]
        public HttpStatusCode Status { get; set; }

        [JsonPropertyName("result")]
        public IEnumerable<T>? Result { get; set; }


        public ResponseV3() 
        {
            Status = 0;
            Result = null;
        }
    }

    internal class EntryResponseV3 : ResponseV3<EntryV3>
    {
    }
}
