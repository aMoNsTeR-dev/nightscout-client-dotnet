namespace UnitTests
{
    [TestClass]
    [TestCategory("Integration")]
    public class UnitTest
    {
        private static INightscoutRestApiClient? _nsv1;
        private static INightscoutRestApiClient? _nsv3;

        [ClassInitialize]
        public static void InitOnce(TestContext context)
        {
            string? nsUrl = context.Properties["nightscoutUrl"]?.ToString();
            string? nsToken = context.Properties["tokenInUrl"]?.ToString();

            if (string.IsNullOrWhiteSpace(nsUrl) || nsUrl.Equals("https://NIGHTSCOUT_URL", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _nsv1 = new NightscoutRestApiV1Client(nsUrl, ApiKeyType.TokenInUrl, nsToken ?? string.Empty);
            _nsv3 = new NightscoutRestApiV3Client(nsUrl, nsToken ?? string.Empty);
        }

        [ClassCleanup]
        public static void Cleanup()
        {
            _nsv1?.Dispose();
            _nsv3?.Dispose();
        }

        [TestMethod]
        public async Task GetEntriesV1()
        {
            if (_nsv1 == null)
            {
                Assert.Inconclusive("Integration test skipped: nightscoutUrl is not configured in runsettings.");
            }

            IReadOnlyList<Entry> entries = await _nsv1.GetEntriesAsync(string.Empty, 1);
            Assert.AreEqual(1, entries.Count);
        }

        [TestMethod]
        public async Task GetEntriesV3()
        {
            if (_nsv3 == null)
            {
                Assert.Inconclusive("Integration test skipped: nightscoutUrl is not configured in runsettings.");
            }

            IReadOnlyList<Entry> entries = await _nsv3.GetEntriesAsync(string.Empty, 1);
            Assert.AreEqual(1, entries.Count);
        }
    }
}