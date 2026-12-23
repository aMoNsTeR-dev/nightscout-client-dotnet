using NightscoutClientDotNet.Exceptions;
using NightscoutClientDotNet.Interfaces;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NightscoutClientDotNet
{
    public class NightscoutRestApiV3Client : NightscoutRestApiClientBase, INightscoutRestApiClient
    {
        private const string ApiPath = "/api/v3/";
        private const string AuthPath = "/api/v2/authorization/request/";
        private const int TokenRefreshSkewSeconds = 60;

        private readonly SemaphoreSlim _authLock = new SemaphoreSlim(1, 1);
        private string? _token;
        private DateTimeOffset _tokenExpiryUtc = DateTimeOffset.MinValue;

        public NightscoutRestApiV3Client(string baseAddress)
            : this(baseAddress, string.Empty)
        {
        }

        public NightscoutRestApiV3Client(string baseAddress, string apiKey)
            : this(new NightscoutClientOptions
            {
                BaseAddress = baseAddress,
                AuthenticationType = string.IsNullOrEmpty(apiKey) ? ApiKeyType.None : ApiKeyType.JwToken,
                ApiKey = apiKey
            })
        {
        }

        public NightscoutRestApiV3Client(NightscoutClientOptions options, HttpClient? httpClient = null)
            : base(options, httpClient)
        {
        }

        public async Task<IReadOnlyList<Entry>> GetEntriesAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            string queryString = BuildQueryString(query, count);
            EntryListResponseV3 response = await ExecuteWithAuthRetryAsync<EntryListResponseV3>(HttpMethod.Get, "entries", queryString, null, cancellationToken).ConfigureAwait(false);
            return response.Result ?? new List<EntryV3>();
        }

        public async Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            ServerStatusResponseV3 response = await ExecuteWithAuthRetryAsync<ServerStatusResponseV3>(HttpMethod.Get, "status", null, null, cancellationToken).ConfigureAwait(false);
            if (response.Result == null)
            {
                throw new NightscoutApiException("Nightscout API v3 returned an empty status result.", response.Status);
            }

            return response.Result;
        }

        public async Task<IReadOnlyList<Treatment>> GetTreatmentsAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            string queryString = BuildQueryString(query, count);
            TreatmentListResponseV3 response = await ExecuteWithAuthRetryAsync<TreatmentListResponseV3>(HttpMethod.Get, "treatments", queryString, null, cancellationToken).ConfigureAwait(false);
            return response.Result ?? new List<Treatment>();
        }

        public async Task<Entry> CreateEntryAsync(Entry entry, CancellationToken cancellationToken = default)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            ThrowIfDisposed();

            EntryResponseV3 response = await ExecuteWithAuthRetryAsync<EntryResponseV3>(HttpMethod.Post, "entries", null, entry, cancellationToken).ConfigureAwait(false);
            return response.Result ?? entry;
        }

        private async Task<T> ExecuteWithAuthRetryAsync<T>(HttpMethod method, string resource, string? query, object? body, CancellationToken cancellationToken)
        {
            if (!string.IsNullOrEmpty(ApiKey) && NeedsAuthentication())
            {
                await AuthenticateAsync(forceRefresh: false, cancellationToken).ConfigureAwait(false);
            }

            string url = BuildUrl(ApiPath, resource, query);
            using HttpRequestMessage firstRequest = CreateRequest(method, url, body, _token);
            using HttpResponseMessage firstResponse = await HttpClient.SendAsync(firstRequest, cancellationToken).ConfigureAwait(false);
            string firstContent = await ReadContentAsStringAsync(firstResponse, cancellationToken).ConfigureAwait(false);

            if (firstResponse.StatusCode == HttpStatusCode.Unauthorized && !string.IsNullOrEmpty(ApiKey))
            {
                await AuthenticateAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);

                using HttpRequestMessage retryRequest = CreateRequest(method, url, body, _token);
                return await SendAndDeserializeAsync<T>(retryRequest, cancellationToken).ConfigureAwait(false);
            }

            if (!firstResponse.IsSuccessStatusCode)
            {
                throw new NightscoutApiException(
                    $"Nightscout API v3 request failed with status {(int)firstResponse.StatusCode} ({firstResponse.ReasonPhrase}).",
                    firstResponse.StatusCode,
                    firstContent);
            }

            T parsed = DeserializeOrThrow<T>(firstContent, firstResponse.StatusCode);

            if (parsed is IResponseV3 v3Response && v3Response.Status == HttpStatusCode.Unauthorized && !string.IsNullOrEmpty(ApiKey))
            {
                await AuthenticateAsync(forceRefresh: true, cancellationToken).ConfigureAwait(false);

                using HttpRequestMessage retryRequest = CreateRequest(method, url, body, _token);
                return await SendAndDeserializeAsync<T>(retryRequest, cancellationToken).ConfigureAwait(false);
            }

            return parsed;
        }

        private bool NeedsAuthentication()
        {
            if (string.IsNullOrEmpty(_token))
            {
                return true;
            }

            if (_tokenExpiryUtc != DateTimeOffset.MinValue && DateTimeOffset.UtcNow >= _tokenExpiryUtc.AddSeconds(-TokenRefreshSkewSeconds))
            {
                return true;
            }

            return false;
        }

        private async Task AuthenticateAsync(bool forceRefresh, CancellationToken cancellationToken)
        {
            await _authLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!forceRefresh && !NeedsAuthentication())
                {
                    return;
                }

                string escapedKey = Uri.EscapeDataString(ApiKey);
                string authUrl = BuildUrl(AuthPath, escapedKey);

                using HttpRequestMessage authRequest = CreateRequest(HttpMethod.Get, authUrl);
                AuthenticationResponse authResponse = await SendAndDeserializeAsync<AuthenticationResponse>(authRequest, cancellationToken).ConfigureAwait(false);

                if (string.IsNullOrEmpty(authResponse.Token))
                {
                    throw new NightscoutApiException("Nightscout authorization endpoint did not return a JWT token.", HttpStatusCode.Unauthorized);
                }

                _token = authResponse.Token;
                _tokenExpiryUtc = authResponse.Exp > 0
                    ? DateTimeOffset.FromUnixTimeSeconds(authResponse.Exp)
                    : DateTimeOffset.MinValue;
            }
            finally
            {
                _authLock.Release();
            }
        }

        private static string BuildQueryString(string? query, int count)
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(query))
            {
                parts.Add(query!.Trim().TrimStart('?', '&'));
            }

            if (count >= 0)
            {
                parts.Add($"sort$desc=date&limit={count}");
            }

            return string.Join("&", parts);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _authLock.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
