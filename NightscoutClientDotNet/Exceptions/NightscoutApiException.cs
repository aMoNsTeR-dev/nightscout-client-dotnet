using System;
using System.Net;

namespace NightscoutClientDotNet.Exceptions
{
    public class NightscoutApiException : Exception
    {
        public HttpStatusCode? StatusCode { get; }

        public string? ResponseBody { get; }

        public NightscoutApiException(string message)
            : base(message)
        {
        }

        public NightscoutApiException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        public NightscoutApiException(string message, HttpStatusCode? statusCode, string? responseBody = null, Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            ResponseBody = responseBody;
        }
    }
}
