using System;

namespace NightscoutClientDotNet.Models.Enums
{
    public enum GlucoseUnit
    {
        MgDl = 0,
        MmolL = 1
    }

    public static class GlucoseConverter
    {
        private const double ConversionFactor = 18.0182;

        public static double MgDlToMmolL(double mgDl) => Math.Round(mgDl / ConversionFactor, 1, MidpointRounding.AwayFromZero);

        public static double MmolLToMgDl(double mmolL) => Math.Round(mmolL * ConversionFactor, 0, MidpointRounding.AwayFromZero);
    }
}
