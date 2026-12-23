using System.Net;

namespace UnitTests
{
    [TestClass]
    public class NightscoutRestApiV3ClientTests
    {
        [TestMethod]
        public async Task GetEntriesAsync_ProactivelyAuthenticates_AndReusesValidToken()
        {
            long futureExp = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
            int authCalls = 0;

            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.StartsWith("/api/v2/authorization/request/"))
                {
                    authCalls++;
                    return MockHttpMessageHandler.JsonResponse($$"""{"token":"jwt-1","sub":"reader","iat":1700000000,"exp":{{futureExp}}}""");
                }

                return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":[{"_id":"1","sgv":135,"delta":-1,"direction":"Flat","type":"sgv","date":1700000000000}]}""");
            });

            using var httpClient = new HttpClient(handler);
            var options = new NightscoutClientOptions
            {
                BaseAddress = "https://example.com/",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "access token/1"
            };
            using var client = new NightscoutRestApiV3Client(options, httpClient);

            var first = await client.GetEntriesAsync(count: 1);
            var second = await client.GetEntriesAsync(count: 1);

            Assert.AreEqual(1, authCalls);
            Assert.AreEqual(1, first.Count);
            Assert.AreEqual(1, second.Count);
            Assert.AreEqual("/api/v2/authorization/request/access%20token%2F1", handler.Requests[0].RequestUri!.AbsolutePath);
            Assert.AreEqual("jwt-1", handler.Requests[1].Headers.Authorization?.Parameter);
            Assert.AreEqual("https://example.com/api/v3/entries?sort$desc=date&limit=1", handler.Requests[1].RequestUri!.AbsoluteUri);
        }

        [TestMethod]
        public async Task GetEntriesAsync_RefreshesTokenWhenExpired()
        {
            int authCalls = 0;
            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.StartsWith("/api/v2/authorization/request/"))
                {
                    authCalls++;
                    long exp = authCalls == 1
                        ? DateTimeOffset.UtcNow.AddSeconds(10).ToUnixTimeSeconds() // within 60s skew -> triggers refresh
                        : DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
                    return MockHttpMessageHandler.JsonResponse($$"""{"token":"jwt-{{authCalls}}","exp":{{exp}}}""");
                }

                return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":[]}""");
            });

            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "key"
            }, httpClient);

            await client.GetEntriesAsync(count: 1);
            await client.GetEntriesAsync(count: 1);

            Assert.AreEqual(2, authCalls);
            Assert.AreEqual("jwt-2", handler.Requests.Last().Headers.Authorization?.Parameter);
        }

        [TestMethod]
        public async Task GetEntriesAsync_RetriesOnceOn401()
        {
            long futureExp = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
            int authCalls = 0;
            int entriesCalls = 0;

            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.StartsWith("/api/v2/authorization/request/"))
                {
                    authCalls++;
                    return MockHttpMessageHandler.JsonResponse($$"""{"token":"jwt-{{authCalls}}","exp":{{futureExp}}}""");
                }

                entriesCalls++;
                if (entriesCalls == 1)
                {
                    return MockHttpMessageHandler.JsonResponse("""{"status":401}""", HttpStatusCode.Unauthorized);
                }

                return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":[{"_id":"ok","sgv":102,"type":"sgv","date":1700000000000}]}""");
            });

            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "key"
            }, httpClient);

            var entries = await client.GetEntriesAsync(count: 1);

            Assert.AreEqual(2, authCalls);
            Assert.AreEqual(2, entriesCalls);
            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual("ok", entries[0].Id);
        }

        [TestMethod]
        public async Task GetEntriesAsync_RetriesOnceOnBodyStatus401()
        {
            long futureExp = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
            int authCalls = 0;
            int entriesCalls = 0;

            var handler = new MockHttpMessageHandler(req =>
            {
                if (req.RequestUri!.AbsolutePath.StartsWith("/api/v2/authorization/request/"))
                {
                    authCalls++;
                    return MockHttpMessageHandler.JsonResponse($$"""{"token":"jwt-{{authCalls}}","exp":{{futureExp}}}""");
                }

                entriesCalls++;
                if (entriesCalls == 1)
                {
                    return MockHttpMessageHandler.JsonResponse("""{"status":401,"result":null}""", HttpStatusCode.OK);
                }

                return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":[{"_id":"ok2","sgv":99,"type":"sgv","date":1700000000000}]}""");
            });

            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "key"
            }, httpClient);

            var entries = await client.GetEntriesAsync(count: 1);

            Assert.AreEqual(2, authCalls);
            Assert.AreEqual(2, entriesCalls);
            Assert.AreEqual("ok2", entries[0].Id);
        }

        [TestMethod]
        public async Task GetStatusTreatmentsAndCreateEntry_WorkProperly()
        {
            long futureExp = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds();
            var handler = new MockHttpMessageHandler(req =>
            {
                string path = req.RequestUri!.AbsolutePath;
                if (path.StartsWith("/api/v2/authorization/request/"))
                {
                    return MockHttpMessageHandler.JsonResponse($$"""{"token":"jwt-ok","exp":{{futureExp}}}""");
                }

                if (path.EndsWith("/status"))
                {
                    return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":{"status":"ok","version":"15.0.0","apiEnabled":true}}""");
                }

                if (path.EndsWith("/treatments"))
                {
                    return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":[{"_id":"tr1","eventType":"Correction Bolus","insulin":1.2}]}""");
                }

                if (path.EndsWith("/entries") && req.Method == HttpMethod.Post)
                {
                    return MockHttpMessageHandler.JsonResponse("""{"status":200,"result":{"_id":"ent1","sgv":123,"type":"sgv"}}""");
                }

                return MockHttpMessageHandler.JsonResponse("{}", HttpStatusCode.NotFound);
            });

            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "key"
            }, httpClient);

            var status = await client.GetStatusAsync();
            var treatments = await client.GetTreatmentsAsync(count: 1);
            var created = await client.CreateEntryAsync(new EntryV3 { Sgv = 123, Type = "sgv" });

            Assert.AreEqual("ok", status.Status);
            Assert.AreEqual(1, treatments.Count);
            Assert.AreEqual("ent1", created.Id);
        }

        [TestMethod]
        public async Task GetEntriesAsync_WhenAuthFails_ThrowsNightscoutApiException()
        {
            var handler = new MockHttpMessageHandler(_ =>
                MockHttpMessageHandler.JsonResponse("""{"status":401,"message":"Invalid token"}""", HttpStatusCode.Unauthorized));
            using var httpClient = new HttpClient(handler);
            using var client = new NightscoutRestApiV3Client(new NightscoutClientOptions
            {
                BaseAddress = "https://example.com",
                AuthenticationType = ApiKeyType.JwToken,
                ApiKey = "bad-key"
            }, httpClient);

            var ex = await Assert.ThrowsExceptionAsync<NightscoutApiException>(() => client.GetEntriesAsync(count: 1));
            Assert.AreEqual(HttpStatusCode.Unauthorized, ex.StatusCode);
        }
    }
}
