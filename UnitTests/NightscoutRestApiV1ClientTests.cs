using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace UnitTests
{
    [TestClass]
    public class NightscoutRestApiV1ClientTests
    {
        [TestMethod]
        public async Task GetEntriesAsync_NormalizesTrailingSlash_AndBuildsQuery()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""[{"_id":"1","sgv":120,"delta":2.5,"direction":"Flat","type":"sgv","date":1700000000000,"dateString":"2023-11-14T22:13:20.000Z"}]"""));
            using var httpClient = new HttpClient(handler);
            var options = new NightscoutClientOptions
            {
                BaseAddress = "https://example.com///",
                AuthenticationType = ApiKeyType.TokenInUrl,
                ApiKey = "my token+1"
            };
            using var client = new NightscoutRestApiV1Client(options, httpClient);

            var entries = await client.GetEntriesAsync("find[sgv][$gt]=100", 5);

            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual(120, entries[0].Sgv);
            Assert.AreEqual("→", entries[0].Arrow);
            Assert.AreEqual("https://example.com/api/v1/entries?find[sgv][$gt]=100&count=5&token=my%20token%2B1", handler.Requests[0].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetEntriesAsync_WithPlainApiSecret_HashesWithSha1()
        {
            var handler = new MockHttpMessageHandler(_ => MockHttpMessageHandler.JsonResponse("[]"));
            using var httpClient = new HttpClient(handler);
            var options = new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.ApiSecret,
                ApiKey = "my-secret-password",
                HashApiSecret = true
            };
            using var client = new NightscoutRestApiV1Client(options, httpClient);

            await client.GetEntriesAsync(count: 1);

            string expectedHash = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes("my-secret-password"))).ToLowerInvariant();
            Assert.IsTrue(handler.Requests[0].Headers.TryGetValues("api-secret", out var values));
            Assert.AreEqual(expectedHash, values!.Single());
        }

        [TestMethod]
        public async Task GetEntriesAsync_WithPreHashedApiSecret_DoesNotDoubleHash()
        {
            const string preHashed = "0123456789abcdef0123456789abcdef01234567";
            var handler = new MockHttpMessageHandler(_ => MockHttpMessageHandler.JsonResponse("[]"));
            using var httpClient = new HttpClient(handler);
            var options = new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.ApiSecret,
                ApiKey = preHashed,
                HashApiSecret = true
            };
            using var client = new NightscoutRestApiV1Client(options, httpClient);

            await client.GetEntriesAsync(count: 1);

            Assert.IsTrue(handler.Requests[0].Headers.TryGetValues("api-secret", out var values));
            Assert.AreEqual(preHashed, values!.Single());
        }

        [TestMethod]
        public async Task GetEntriesAsync_WithJwToken_SetsBearerHeader()
        {
            var handler = new MockHttpMessageHandler(_ => MockHttpMessageHandler.JsonResponse("[]"));
            using var httpClient = new HttpClient(handler);
            var options = new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "jwt-abc"
            };
            using var client = new NightscoutRestApiV1Client(options, httpClient);

            await client.GetEntriesAsync(count: 1);

            Assert.AreEqual("Bearer", handler.Requests[0].Headers.Authorization?.Scheme);
            Assert.AreEqual("jwt-abc", handler.Requests[0].Headers.Authorization?.Parameter);
        }

        [TestMethod]
        public async Task GetStatusAsync_DeserializesServerStatus()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""{"status":"ok","name":"nightscout","version":"15.0.0","apiEnabled":true,"settings":{"units":"mmol","thresholds":{"bgHigh":260,"bgTargetTop":180,"bgTargetBottom":80,"bgLow":55}}}"""));
            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV1Client(new NightscoutClientOptions { BaseAddress = "https://example.com" }, httpClient);

            var status = await client.GetStatusAsync();

            Assert.AreEqual("ok", status.Status);
            Assert.AreEqual("15.0.0", status.Version);
            Assert.IsTrue(status.ApiEnabled);
            Assert.AreEqual("mmol", status.Settings?.Units);
            Assert.AreEqual(180, status.Settings?.Thresholds?.BgTargetTop);
            Assert.AreEqual("https://example.com/api/v1/status.json", handler.Requests[0].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetTreatmentsAsync_DeserializesTreatments()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""[{"_id":"t1","eventType":"Meal Bolus","created_at":"2026-01-01T10:00:00Z","mills":1767261600000,"insulin":3.5,"carbs":45}]"""));
            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV1Client(new NightscoutClientOptions { BaseAddress = "https://example.com" }, httpClient);

            var treatments = await client.GetTreatmentsAsync(count: 2);

            Assert.AreEqual(1, treatments.Count);
            Assert.AreEqual("Meal Bolus", treatments[0].EventType);
            Assert.AreEqual(3.5, treatments[0].Insulin);
            Assert.AreEqual(45, treatments[0].Carbs);
            Assert.AreEqual("https://example.com/api/v1/treatments?count=2", handler.Requests[0].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task CreateEntryAsync_PostsJsonAndReturnsCreatedEntry()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""[{"_id":"new1","sgv":110,"type":"sgv","direction":"Flat","date":1700000000000}]"""));
            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV1Client(new NightscoutClientOptions { BaseAddress = "https://example.com" }, httpClient);

            var created = await client.CreateEntryAsync(new EntryV1 { Sgv = 110, Type = "sgv", Direction = "Flat" });

            Assert.AreEqual(HttpMethod.Post, handler.Requests[0].Method);
            Assert.AreEqual("new1", created.Id);
            StringAssert.Contains(handler.RequestBodies[0], "\"sgv\":110");
        }

        [TestMethod]
        public async Task GetEntriesAsync_OnHttpError_ThrowsNightscoutApiException()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""{"error":"unauthorized"}""", HttpStatusCode.Unauthorized));
            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV1Client(new NightscoutClientOptions { BaseAddress = "https://example.com" }, httpClient);

            var ex = await Assert.ThrowsExceptionAsync<NightscoutApiException>(() => client.GetEntriesAsync(count: 1));
            Assert.AreEqual(HttpStatusCode.Unauthorized, ex.StatusCode);
            StringAssert.Contains(ex.ResponseBody, "unauthorized");
        }
    }
}
