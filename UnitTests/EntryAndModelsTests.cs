namespace UnitTests
{
    [TestClass]
    public class EntryAndModelsTests
    {
        [TestMethod]
        public void MinutesAgo_UsesUtcEpoch_WithoutDoubleOffset()
        {
            var fiveMinutesAgo = DateTimeOffset.UtcNow.AddMinutes(-5).AddSeconds(-5);
            var entryV1 = new EntryV1
            {
                Epoch = (ulong)fiveMinutesAgo.ToUnixTimeMilliseconds(),
                DateString = fiveMinutesAgo.ToOffset(TimeSpan.FromHours(2)).ToString("o"),
                UtcOffset = 120
            };

            var entryV3 = new EntryV3
            {
                Epoch = (ulong)fiveMinutesAgo.ToUnixTimeMilliseconds(),
                UtcOffset = -300
            };

            Assert.AreEqual(5, entryV1.MinutesAgo);
            Assert.AreEqual(5, entryV3.MinutesAgo);
        }

        [DataTestMethod]
        [DataRow("DoubleUp", TrendDirection.DoubleUp, "⇈")]
        [DataRow("SingleUp", TrendDirection.SingleUp, "↑")]
        [DataRow("FortyFiveUp", TrendDirection.FortyFiveUp, "↗")]
        [DataRow("Flat", TrendDirection.Flat, "→")]
        [DataRow("FortyFiveDown", TrendDirection.FortyFiveDown, "↘")]
        [DataRow("SingleDown", TrendDirection.SingleDown, "↓")]
        [DataRow("DoubleDown", TrendDirection.DoubleDown, "⇊")]
        [DataRow("NOT COMPUTABLE", TrendDirection.NotComputable, "?")]
        [DataRow("RATE OUT OF RANGE", TrendDirection.RateOutOfRange, "⇕")]
        [DataRow("Unknown", TrendDirection.None, "")]
        public void TrendDirection_AndArrow_MapCorrectly(string direction, TrendDirection expectedTrend, string expectedArrow)
        {
            var entry = new EntryV3 { Direction = direction };

            Assert.AreEqual(expectedTrend, entry.TrendDirection);
            Assert.AreEqual(expectedArrow, entry.Arrow);
        }

        [TestMethod]
        public void GlucoseConverter_ConvertsAccurately()
        {
            Assert.AreEqual(10.0, GlucoseConverter.MgDlToMmolL(180));
            Assert.AreEqual(180.0, GlucoseConverter.MmolLToMgDl(10.0));
        }

        [TestMethod]
        public void EntryToString_UsesInvariantCultureForMgDlAndMmolL()
        {
            var prevCulture = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("it-IT");
                var entry = new EntryV3
                {
                    Sgv = 108,
                    Delta = 3.6,
                    Direction = "FortyFiveUp",
                    Epoch = (ulong)DateTimeOffset.UtcNow.AddMinutes(-2).AddSeconds(-5).ToUnixTimeMilliseconds()
                };

                string mgdl = entry.ToString(GlucoseUnit.MgDl);
                string mmol = entry.ToString(GlucoseUnit.MmolL);

                Assert.AreEqual("108 ↗ (+3.6 mg/dl, 2 min. ago)", mgdl);
                Assert.AreEqual("6.0 ↗ (+0.2 mmol/L, 2 min. ago)", mmol);
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = prevCulture;
            }
        }
    }
}
