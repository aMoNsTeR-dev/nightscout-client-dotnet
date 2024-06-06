namespace UnitTests
{
    [TestClass]
    public class UnitTest
    {
        private static INightscoutRestApiClient _nsv1;
        private static INightscoutRestApiClient _nsv3;


        [ClassInitialize]
        public static void InitOnce(TestContext context)
        {
            string nsUrl = context.Properties["nightscoutUrl"].ToString();
            string nsToken = context.Properties["tokenInUrl"].ToString();

            _nsv1 = new NightscoutRestApiV1Client(nsUrl, NightscoutClientDotNet.Models.Enums.ApiKeyType.TokenInUrl, nsToken);
            _nsv3 = new NightscoutRestApiV3Client(nsUrl, nsToken);
        }

        [ClassCleanup]
        public static void Cleanup()
        {
            // TODO Cleanup
        }


        [TestMethod]
        public async Task GetEntriesV1()
        {
            IEnumerable<Entry> entries = await _nsv1.GetEntriesAsync("", 1);
            Assert.AreEqual(1, entries.Count());
        }

        [TestMethod]
        public async Task GetEntriesV3()
        {
            IEnumerable<Entry> entries = await _nsv3.GetEntriesAsync("", 1);
            Assert.AreEqual(1, entries.Count());
        }
    }
}