namespace NightscoutClientDotNet.Models.Enums
{
    public enum TrendDirection
    {
        None = 0,
        DoubleUp = 1,
        SingleUp = 2,
        FortyFiveUp = 3,
        Flat = 4,
        FortyFiveDown = 5,
        SingleDown = 6,
        DoubleDown = 7,
        NotComputable = 8,
        RateOutOfRange = 9
    }

    public static class TrendDirectionExtensions
    {
        public static TrendDirection Parse(string? direction)
        {
            return direction switch
            {
                "DoubleUp" => TrendDirection.DoubleUp,
                "SingleUp" => TrendDirection.SingleUp,
                "FortyFiveUp" => TrendDirection.FortyFiveUp,
                "Flat" => TrendDirection.Flat,
                "FortyFiveDown" => TrendDirection.FortyFiveDown,
                "SingleDown" => TrendDirection.SingleDown,
                "DoubleDown" => TrendDirection.DoubleDown,
                "NOT COMPUTABLE" => TrendDirection.NotComputable,
                "RATE OUT OF RANGE" => TrendDirection.RateOutOfRange,
                _ => TrendDirection.None
            };
        }

        public static string ToArrow(this TrendDirection direction)
        {
            return direction switch
            {
                TrendDirection.Flat => "→",
                TrendDirection.FortyFiveUp => "↗",
                TrendDirection.FortyFiveDown => "↘",
                TrendDirection.SingleUp => "↑",
                TrendDirection.SingleDown => "↓",
                TrendDirection.DoubleUp => "⇈",
                TrendDirection.DoubleDown => "⇊",
                TrendDirection.NotComputable => "?",
                TrendDirection.RateOutOfRange => "⇕",
                _ => string.Empty
            };
        }
    }
}
