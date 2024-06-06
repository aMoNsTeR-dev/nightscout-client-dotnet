using NightscoutClientDotNet.Interfaces;
using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using RestSharp;
using System.Collections.Generic;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;

namespace NightscoutClientDotNet
{
    public class NightscoutRestApiV3Client : INightscoutRestApiClient
    {
        private const string _API_PATH = "/api/v3/";
        private readonly string _baseAddress;
        private readonly ApiKeyType _authenticationType;
        private readonly string _apiKey;
        private readonly RestClient _client;
        private readonly RestClient _authClient;
        private string? _token;


        public NightscoutRestApiV3Client(string baseAddress) : this(baseAddress, string.Empty) { }

        public NightscoutRestApiV3Client(string baseAddress, string apiKey)
        {
            _baseAddress = baseAddress;
            _authenticationType = ApiKeyType.JwToken;
            _apiKey = apiKey;            

            _client = new RestClient(new RestClientOptions { BaseUrl = new System.Uri($"{baseAddress}{_API_PATH}"), RemoteCertificateValidationCallback = RemoteCertificateValidationCallback});
            _authClient = new RestClient(new RestClientOptions { BaseUrl = new System.Uri($"{baseAddress}/api/v2/authorization/request/"), RemoteCertificateValidationCallback = RemoteCertificateValidationCallback});
            
            _token = string.Empty;
        }


        public async Task<IEnumerable<Entry>> GetEntriesAsync(string query, int count)
        {
            string countString = count >= 0 ? $"{(!string.IsNullOrEmpty(query) ? '&'.ToString() : string.Empty)}sort$desc=date&limit={count}" : string.Empty;
            string queryString = string.Empty;
            if (!string.IsNullOrEmpty(query) || count >= 0) 
            {
                queryString = $"?{query}{countString}";
            }

            RestResponse<EntryResponseV3> response = await _client.ExecuteAsync<EntryResponseV3>(this.BuildRequest($"entries{queryString}", Method.Get));

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized || response?.Data?.Status == System.Net.HttpStatusCode.Unauthorized)
            {
                if (await Authenticate())
                {
                    response = await _client.ExecuteAsync<EntryResponseV3>(this.BuildRequest($"entries{queryString}", Method.Get));
                }
            }

            if (!response.IsSuccessful || response?.Data == null)
            {
                return new List<EntryV3>();
            }

            return response.Data.Result ?? new List<EntryV3>();
        }

        private async Task<bool> Authenticate()
        {            
            RestResponse<AuthenticationResponse> response = await _authClient.ExecuteAsync<AuthenticationResponse>(new RestRequest(_apiKey, Method.Get));
            if (!response.IsSuccessful || response?.Data == null)
            {
                return false;
            }
            _token = response.Data.Token;
            return true;
        }

        private bool RemoteCertificateValidationCallback(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors sslPolicyErrors)
        {
            return true;
        }

        private RestRequest BuildRequest(string resource, RestSharp.Method method, object? body = null)
        {
            if (_authenticationType == ApiKeyType.TokenInUrl) 
            {
                resource = $"{resource}{(resource.Contains('?') ? '&' : '?')}token={_apiKey}";
            }

            RestRequest request = new RestRequest(resource, method);

            if (body != null)
            {
                request.AddJsonBody(body);
            }

            switch (_authenticationType)
            {
                case ApiKeyType.ApiSecret:
                    request.AddHeader("api-secret", _apiKey);
                    break;

                case ApiKeyType.JwToken:
                    request.AddHeader("Authorization", $"Bearer {_token}");
                    break;

                case ApiKeyType.TokenInUrl:
                case ApiKeyType.None:
                default:
                    break;
            }

            return request;
        }
    }
}
