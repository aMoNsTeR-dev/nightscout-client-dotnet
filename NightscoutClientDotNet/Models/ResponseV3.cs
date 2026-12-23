using System.Collections.Generic;
using System.Net;
using System.Text.Json.Serialization;

namespace NightscoutClientDotNet.Models
{
    internal interface IResponseV3
    {
        HttpStatusCode Status { get; }
    }

    internal class ResponseV3<T> : IResponseV3
    {
        [JsonPropertyName("status")]
        public HttpStatusCode Status { get; set; }

        [JsonPropertyName("result")]
        public T? Result { get; set; }
    }

    internal class EntryListResponseV3 : ResponseV3<List<EntryV3>>
    {
    }

    internal class EntryResponseV3 : ResponseV3<EntryV3>
    {
    }

    internal class TreatmentListResponseV3 : ResponseV3<List<Treatment>>
    {
    }

    internal class ServerStatusResponseV3 : ResponseV3<ServerStatus>
    {
    }
}
