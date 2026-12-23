using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using NightscoutTrayWatcher.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NightscoutTrayWatcher.Utils
{
    internal static class NightscoutUtils
    {
        private const int IconSize = 32;

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon CreateIconFromEntry(Entry entry, Settings settings)
        {
            double displayValue = settings.GlucoseUnit == GlucoseUnit.MmolL
                ? GlucoseConverter.MgDlToMmolL(entry.Sgv)
                : entry.Sgv;

            string text = settings.GlucoseUnit == GlucoseUnit.MmolL
                ? displayValue.ToString("0.0", CultureInfo.InvariantCulture)
                : ((int)Math.Round(displayValue)).ToString(CultureInfo.InvariantCulture);

            bool isStale = entry.MinutesAgo > settings.StaleMinutes;

            Color textColor = GetGlucoseColor(entry.Sgv, settings, isStale);
            FontStyle fontStyle = isStale ? FontStyle.Bold | FontStyle.Strikeout : FontStyle.Bold;

            using var bitmap = new Bitmap(IconSize, IconSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using var brush = new SolidBrush(textColor);
                using var valueFormat = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Near,
                    FormatFlags = StringFormatFlags.NoWrap
                };

                float fontSize = FindBestFontSize(graphics, text, "Arial", fontStyle, valueFormat, startSize: 22f, minSize: 13f, maxWidth: IconSize);
                using var valueFont = new Font("Arial", fontSize, fontStyle, GraphicsUnit.Pixel);
                graphics.DrawString(text, valueFont, brush, new RectangleF(0, -1, IconSize, 20), valueFormat);

                DrawTrendArrow(graphics, entry.TrendDirection, textColor);
            }

            return BitmapToIcon(bitmap);
        }

        public static Icon CreateStatusIcon(string symbol, Color color)
        {
            using var bitmap = new Bitmap(IconSize, IconSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using var brush = new SolidBrush(color);
                using var font = new Font("Arial", 20f, FontStyle.Bold, GraphicsUnit.Pixel);
                using var format = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                graphics.DrawString(symbol, font, brush, new RectangleF(0, 0, IconSize, IconSize), format);
            }

            return BitmapToIcon(bitmap);
        }

        private static float FindBestFontSize(
            Graphics graphics,
            string text,
            string fontFamily,
            FontStyle fontStyle,
            StringFormat format,
            float startSize,
            float minSize,
            float maxWidth)
        {
            for (float size = startSize; size >= minSize; size -= 0.5f)
            {
                using var font = new Font(fontFamily, size, fontStyle, GraphicsUnit.Pixel);
                SizeF measured = graphics.MeasureString(text, font, int.MaxValue, format);
                if (measured.Width <= maxWidth)
                {
                    return size;
                }
            }

            return minSize;
        }

        private static void DrawTrendArrow(Graphics graphics, TrendDirection direction, Color color)
        {
            switch (direction)
            {
                case TrendDirection.Flat:
                    DrawVectorArrow(graphics, new PointF(5f, 25f), new PointF(26f, 25f), color, 3.0f, 8.0f, 10.0f);
                    break;
                case TrendDirection.FortyFiveUp:
                    DrawVectorArrow(graphics, new PointF(9f, 30f), new PointF(23f, 20f), color, 3.0f, 7.5f, 9.5f);
                    break;
                case TrendDirection.FortyFiveDown:
                    DrawVectorArrow(graphics, new PointF(9f, 20f), new PointF(23f, 30f), color, 3.0f, 7.5f, 9.5f);
                    break;
                case TrendDirection.SingleUp:
                    DrawVectorArrow(graphics, new PointF(16f, 31f), new PointF(16f, 19f), color, 3.0f, 7.0f, 10.0f);
                    break;
                case TrendDirection.SingleDown:
                    DrawVectorArrow(graphics, new PointF(16f, 19f), new PointF(16f, 31f), color, 3.0f, 7.0f, 10.0f);
                    break;
                case TrendDirection.DoubleUp:
                    DrawVectorArrow(graphics, new PointF(10f, 31f), new PointF(10f, 19f), color, 2.5f, 6.5f, 8.5f);
                    DrawVectorArrow(graphics, new PointF(22f, 31f), new PointF(22f, 19f), color, 2.5f, 6.5f, 8.5f);
                    break;
                case TrendDirection.DoubleDown:
                    DrawVectorArrow(graphics, new PointF(10f, 19f), new PointF(10f, 31f), color, 2.5f, 6.5f, 8.5f);
                    DrawVectorArrow(graphics, new PointF(22f, 19f), new PointF(22f, 31f), color, 2.5f, 6.5f, 8.5f);
                    break;
                case TrendDirection.NotComputable:
                    DrawBottomSymbol(graphics, "?", color);
                    break;
                case TrendDirection.RateOutOfRange:
                    DrawBottomSymbol(graphics, "!", color);
                    break;
            }
        }

        private static void DrawVectorArrow(
            Graphics graphics,
            PointF start,
            PointF end,
            Color color,
            float shaftWidth,
            float headLength,
            float headWidth)
        {
            float dx = end.X - start.X;
            float dy = end.Y - start.Y;
            float length = MathF.Sqrt((dx * dx) + (dy * dy));
            if (length <= 0.001f)
            {
                return;
            }

            float ux = dx / length;
            float uy = dy / length;
            float px = -uy;
            float py = ux;

            var shaftEnd = new PointF(end.X - (ux * headLength * 0.65f), end.Y - (uy * headLength * 0.65f));
            var baseCenter = new PointF(end.X - (ux * headLength), end.Y - (uy * headLength));
            var leftCorner = new PointF(baseCenter.X + (px * headWidth * 0.5f), baseCenter.Y + (py * headWidth * 0.5f));
            var rightCorner = new PointF(baseCenter.X - (px * headWidth * 0.5f), baseCenter.Y - (py * headWidth * 0.5f));

            using var pen = new Pen(color, shaftWidth)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Flat
            };
            graphics.DrawLine(pen, start, shaftEnd);

            using var brush = new SolidBrush(color);
            graphics.FillPolygon(brush, new[] { end, leftCorner, rightCorner });
        }

        private static void DrawBottomSymbol(Graphics graphics, string symbol, Color color)
        {
            using var brush = new SolidBrush(color);
            using var font = new Font("Arial", 14f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            graphics.DrawString(symbol, font, brush, new RectangleF(0, 18, IconSize, 14), format);
        }

        private static Color GetGlucoseColor(double sgvMgDl, Settings settings, bool isStale)
        {
            if (isStale)
            {
                return settings.IconTheme == IconTheme.Light ? Color.FromArgb(90, 90, 90) : Color.LightGray;
            }

            if (sgvMgDl <= settings.LowThreshold)
            {
                return settings.IconTheme == IconTheme.Light ? Color.FromArgb(196, 43, 28) : Color.FromArgb(255, 92, 92);
            }

            if (sgvMgDl >= settings.HighThreshold)
            {
                return settings.IconTheme == IconTheme.Light ? Color.FromArgb(194, 102, 0) : Color.FromArgb(255, 196, 61);
            }

            return settings.IconTheme == IconTheme.Light ? Color.FromArgb(24, 24, 24) : Color.White;
        }

        private static Icon BitmapToIcon(Bitmap bitmap)
        {
            IntPtr hIcon = bitmap.GetHicon();
            try
            {
                using Icon temp = Icon.FromHandle(hIcon);
                return (Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }
    }
}
