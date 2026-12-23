using NightscoutClientDotNet.Interfaces;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace NightscoutClientDotNet
{
    public class NightscoutRestApiV1Client : NightscoutRestApiClientBase, INightscoutRestApiClient
    {
        private const string ApiPath = "/api/v1/";

        public NightscoutRestApiV1Client(string baseAddress)
            : this(baseAddress, ApiKeyType.None, string.Empty)
        {
        }

        public NightscoutRestApiV1Client(string baseAddress, ApiKeyType authenticationType, string apiKey)
            : this(new NightscoutClientOptions
            {
                BaseAddress = baseAddress,
                AuthenticationType = authenticationType,
                ApiKey = apiKey
            })
        {
        }

        public NightscoutRestApiV1Client(NightscoutClientOptions options, HttpClient? httpClient = null)
            : base(options, httpClient)
        {
        }

        public async Task<IReadOnlyList<Entry>> GetEntriesAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            string queryString = BuildQueryString(query, count);
            using HttpRequestMessage request = BuildAuthenticatedRequest(HttpMethod.Get, "entries", queryString);
            List<EntryV1> entries = await SendAndDeserializeAsync<List<EntryV1>>(request, cancellationToken).ConfigureAwait(false);
            return entries;
        }

        public async Task<ServerStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            using HttpRequestMessage request = BuildAuthenticatedRequest(HttpMethod.Get, "status.json");
            return await SendAndDeserializeAsync<ServerStatus>(request, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<Treatment>> GetTreatmentsAsync(string? query = null, int count = 10, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            string queryString = BuildQueryString(query, count);
            using HttpRequestMessage request = BuildAuthenticatedRequest(HttpMethod.Get, "treatments", queryString);
            List<Treatment> treatments = await SendAndDeserializeAsync<List<Treatment>>(request, cancellationToken).ConfigureAwait(false);
            return treatments;
        }

        public async Task<Entry> CreateEntryAsync(Entry entry, CancellationToken cancellationToken = default)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            ThrowIfDisposed();

            using HttpRequestMessage request = BuildAuthenticatedRequest(HttpMethod.Post, "entries", body: entry);
            List<EntryV1> created = await SendAndDeserializeAsync<List<EntryV1>>(request, cancellationToken).ConfigureAwait(false);
            return created.FirstOrDefault() ?? entry;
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
                parts.Add($"count={count}");
            }

            return string.Join("&", parts);
        }

        private HttpRequestMessage BuildAuthenticatedRequest(HttpMethod method, string resource, string? query = null, object? body = null)
        {
            string? effectiveQuery = query;
            if (AuthenticationType == ApiKeyType.TokenInUrl && !string.IsNullOrEmpty(ApiKey))
            {
                string escapedTokenParam = $"token={Uri.EscapeDataString(ApiKey)}";
                if (string.IsNullOrEmpty(effectiveQuery))
                {
                    effectiveQuery = escapedTokenParam;
                }
                else if (!effectiveQuery.Contains("token="))
                {
                    effectiveQuery = $"{effectiveQuery}&{escapedTokenParam}";
                }
            }

            string url = BuildUrl(ApiPath, resource, effectiveQuery);
            string? bearerToken = AuthenticationType == ApiKeyType.JwToken && !string.IsNullOrEmpty(ApiKey) ? ApiKey : null;
            HttpRequestMessage request = CreateRequest(method, url, body, bearerToken);

            if (AuthenticationType == ApiKeyType.ApiSecret && !string.IsNullOrEmpty(ApiKey))
            {
                string secret = ComputeSha1HexIfNeeded(ApiKey, HashApiSecret);
                request.Headers.TryAddWithoutValidation("api-secret", secret);
            }

            return request;
        }
    }
}
