using NightscoutClientDotNet.Exceptions;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace NightscoutClientDotNet
{
    public abstract class NightscoutRestApiClientBase : IDisposable
    {
        private static readonly Regex Sha1HexRegex = new Regex("^[0-9a-fA-F]{40}$", RegexOptions.Compiled);

        protected static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        protected readonly string BaseAddress;
        protected readonly ApiKeyType AuthenticationType;
        protected readonly string ApiKey;
        protected readonly bool HashApiSecret;
        protected readonly HttpClient HttpClient;

        private readonly bool _ownsHttpClient;
        private bool _disposed;

        protected NightscoutRestApiClientBase(NightscoutClientOptions options, HttpClient? httpClient = null)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (string.IsNullOrWhiteSpace(options.BaseAddress))
            {
                throw new ArgumentException("BaseAddress must not be null or empty.", nameof(options));
            }

            BaseAddress = options.BaseAddress.Trim().TrimEnd('/');
            AuthenticationType = options.AuthenticationType;
            ApiKey = options.ApiKey ?? string.Empty;
            HashApiSecret = options.HashApiSecret;

            if (httpClient != null)
            {
                HttpClient = httpClient;
                _ownsHttpClient = false;
            }
            else
            {
                var handler = new HttpClientHandler();
                if (options.IgnoreSslErrors)
                {
                    handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;
                }

                HttpClient = new HttpClient(handler, disposeHandler: true)
                {
                    Timeout = options.Timeout > TimeSpan.Zero ? options.Timeout : TimeSpan.FromSeconds(30)
                };
                _ownsHttpClient = true;
            }
        }

        protected string BuildUrl(string apiPath, string resource, string? query = null)
        {
            string trimmedResource = resource.TrimStart('/');
            string url = $"{BaseAddress}{apiPath}{trimmedResource}";

            if (!string.IsNullOrWhiteSpace(query))
            {
                string separator = url.Contains('?') ? "&" : "?";
                url = $"{url}{separator}{query!.TrimStart('?', '&')}";
            }

            return url;
        }

        protected static string ComputeSha1HexIfNeeded(string apiKey, bool hashApiSecret)
        {
            if (!hashApiSecret || string.IsNullOrEmpty(apiKey) || Sha1HexRegex.IsMatch(apiKey))
            {
                return apiKey;
            }

            byte[] inputBytes = Encoding.UTF8.GetBytes(apiKey);
#if NET8_0_OR_GREATER
            byte[] hashBytes = SHA1.HashData(inputBytes);
#else
            using SHA1 sha1 = SHA1.Create();
            byte[] hashBytes = sha1.ComputeHash(inputBytes);
#endif
            return BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();
        }

        protected static StringContent CreateJsonContent<T>(T body)
        {
            string json = JsonSerializer.Serialize(body, JsonOptions);
            return new StringContent(json, Encoding.UTF8, "application/json");
        }

        protected HttpRequestMessage CreateRequest(HttpMethod method, string url, object? body = null, string? bearerToken = null)
        {
            var request = new HttpRequestMessage(method, url);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            }

            if (body != null)
            {
                request.Content = CreateJsonContent(body);
            }

            return request;
        }

        protected async Task<T> SendAndDeserializeAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
            string content = await ReadContentAsStringAsync(response, cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new NightscoutApiException(
                    $"Nightscout API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).",
                    response.StatusCode,
                    content);
            }

            return DeserializeOrThrow<T>(content, response.StatusCode);
        }

        protected static T DeserializeOrThrow<T>(string json, System.Net.HttpStatusCode statusCode)
        {
            try
            {
                T? result = JsonSerializer.Deserialize<T>(json, JsonOptions);
                if (result == null)
                {
                    throw new NightscoutApiException(
                        $"Nightscout API returned null when deserializing {typeof(T).Name}.",
                        statusCode,
                        json);
                }

                return result;
            }
            catch (JsonException ex)
            {
                throw new NightscoutApiException(
                    $"Failed to deserialize Nightscout API response as {typeof(T).Name}.",
                    statusCode,
                    json,
                    ex);
            }
        }

        protected static Task<string> ReadContentAsStringAsync(HttpResponseMessage response, CancellationToken cancellationToken)
        {
#if NET8_0_OR_GREATER
            return response.Content.ReadAsStringAsync(cancellationToken);
#else
            cancellationToken.ThrowIfCancellationRequested();
            return response.Content.ReadAsStringAsync();
#endif
        }

        protected void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().FullName);
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing && _ownsHttpClient)
                {
                    HttpClient.Dispose();
                }

                _disposed = true;
            }
        }

        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }
    }
}
