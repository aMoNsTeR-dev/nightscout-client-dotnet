using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using NightscoutTrayWatcher.Models;
using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DrawingColor = System.Drawing.Color;
using DrawingIcon = System.Drawing.Icon;
using MediaColor = System.Windows.Media.Color;
using MediaPoint = System.Windows.Point;
using MediaRect = System.Windows.Rect;

namespace NightscoutTrayWatcher.Utils
{
    internal static class NightscoutUtils
    {
        private const double DesignSize = 32.0;
        private const int SmCxSmIcon = 49;

        private static readonly Typeface ClockTypeface = new(
            new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontStyles.Normal,
            FontWeights.Normal,
            FontStretches.Normal);

        private static readonly Typeface BoldClockTypeface = new(
            new FontFamily("Segoe UI Variable Text, Segoe UI"),
            FontStyles.Normal,
            FontWeights.SemiBold,
            FontStretches.Normal);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        public static DrawingIcon CreateIconFromEntry(Entry entry, Settings settings)
        {
            double displayValue = settings.GlucoseUnit == GlucoseUnit.MmolL
                ? GlucoseConverter.MgDlToMmolL(entry.Sgv)
                : entry.Sgv;

            string text = settings.GlucoseUnit == GlucoseUnit.MmolL
                ? displayValue.ToString("0.0", CultureInfo.InvariantCulture)
                : ((int)Math.Round(displayValue)).ToString(CultureInfo.InvariantCulture);

            bool isStale = entry.MinutesAgo > settings.StaleMinutes;
            MediaColor mediaColor = ToMediaColor(GetGlucoseColor(entry.Sgv, settings, isStale));
            var brush = new SolidColorBrush(mediaColor);
            brush.Freeze();

            int iconSize = GetTrayIconSize();
            double topBandHeight = Math.Round(iconSize * 0.56);

            var visual = CreateConfiguredVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                DrawCenteredDisplayText(
                    dc,
                    text,
                    ClockTypeface,
                    brush,
                    new MediaRect(0, 0, iconSize, topBandHeight),
                    maxEmSize: Math.Max(11.0, iconSize * 0.72),
                    minEmSize: 8.0,
                    strikeout: isStale);

                double scale = iconSize / DesignSize;
                dc.PushTransform(new ScaleTransform(scale, scale));
                DrawTrendArrow(dc, entry.TrendDirection, brush, mediaColor);
                dc.Pop();
            }

            return RenderVisualToIcon(visual, iconSize);
        }

        public static DrawingIcon CreateStatusIcon(string symbol, DrawingColor color)
        {
            MediaColor mediaColor = ToMediaColor(color);
            var brush = new SolidColorBrush(mediaColor);
            brush.Freeze();

            int iconSize = GetTrayIconSize();
            var visual = CreateConfiguredVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                DrawCenteredDisplayText(
                    dc,
                    symbol,
                    BoldClockTypeface,
                    brush,
                    new MediaRect(0, 0, iconSize, iconSize),
                    maxEmSize: Math.Max(12.0, iconSize * 0.80),
                    minEmSize: 8.0,
                    strikeout: false);
            }

            return RenderVisualToIcon(visual, iconSize);
        }

        private static DrawingVisual CreateConfiguredVisual()
        {
            var visual = new DrawingVisual();
            TextOptions.SetTextFormattingMode(visual, TextFormattingMode.Display);
            TextOptions.SetTextRenderingMode(visual, TextRenderingMode.Grayscale);
            return visual;
        }

        private static int GetTrayIconSize()
        {
            try
            {
                int size = GetSystemMetrics(SmCxSmIcon);
                if (size >= 16 && size <= 64)
                {
                    return size;
                }
            }
            catch
            {
                // Fallback to 32px if GetSystemMetrics is unavailable.
            }

            return (int)DesignSize;
        }

        private static void DrawCenteredDisplayText(
            DrawingContext dc,
            string text,
            Typeface typeface,
            Brush brush,
            MediaRect targetBounds,
            double maxEmSize,
            double minEmSize,
            bool strikeout)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            double emSize = maxEmSize;
            FormattedText formatted = CreateFormattedText(text, typeface, emSize, brush);

            while (emSize > minEmSize && formatted.WidthIncludingTrailingWhitespace > targetBounds.Width)
            {
                emSize -= 0.5;
                formatted = CreateFormattedText(text, typeface, emSize, brush);
            }

            double capHeight = emSize * 0.70;
            double x = Math.Round(targetBounds.X + ((targetBounds.Width - formatted.WidthIncludingTrailingWhitespace) * 0.5));
            double y = Math.Round(targetBounds.Y + ((targetBounds.Height - capHeight) * 0.5) - (formatted.Baseline - capHeight));

            dc.DrawText(formatted, new MediaPoint(x, y));

            if (strikeout)
            {
                double midY = Math.Round(y + formatted.Baseline - (capHeight * 0.5)) + 0.5;
                var pen = new Pen(brush, 1.0);
                pen.Freeze();
                dc.DrawLine(pen, new MediaPoint(Math.Max(0, x - 1), midY), new MediaPoint(x + formatted.WidthIncludingTrailingWhitespace + 1, midY));
            }
        }

        private static FormattedText CreateFormattedText(string text, Typeface typeface, double emSize, Brush brush)
        {
            return new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                emSize,
                brush,
                pixelsPerDip: 1.0);
        }

        private static void DrawTrendArrow(DrawingContext dc, TrendDirection direction, Brush brush, MediaColor color)
        {
            switch (direction)
            {
                case TrendDirection.Flat:
                    DrawCenteredVectorArrow(dc, new MediaPoint(5, 25), new MediaPoint(26, 25), brush, 3.0, 8.0, 10.0);
                    break;
                case TrendDirection.FortyFiveUp:
                    DrawCenteredVectorArrow(dc, new MediaPoint(9, 30), new MediaPoint(23, 20), brush, 3.0, 7.5, 9.5);
                    break;
                case TrendDirection.FortyFiveDown:
                    DrawCenteredVectorArrow(dc, new MediaPoint(9, 20), new MediaPoint(23, 30), brush, 3.0, 7.5, 9.5);
                    break;
                case TrendDirection.SingleUp:
                    DrawCenteredVectorArrow(dc, new MediaPoint(16, 31), new MediaPoint(16, 19), brush, 3.0, 7.0, 10.0);
                    break;
                case TrendDirection.SingleDown:
                    DrawCenteredVectorArrow(dc, new MediaPoint(16, 19), new MediaPoint(16, 31), brush, 3.0, 7.0, 10.0);
                    break;
                case TrendDirection.DoubleUp:
                    DrawVectorArrow(dc, new MediaPoint(10, 31), new MediaPoint(10, 19), brush, 2.5, 6.5, 8.5);
                    DrawVectorArrow(dc, new MediaPoint(22, 31), new MediaPoint(22, 19), brush, 2.5, 6.5, 8.5);
                    break;
                case TrendDirection.DoubleDown:
                    DrawVectorArrow(dc, new MediaPoint(10, 19), new MediaPoint(10, 31), brush, 2.5, 6.5, 8.5);
                    DrawVectorArrow(dc, new MediaPoint(22, 19), new MediaPoint(22, 31), brush, 2.5, 6.5, 8.5);
                    break;
                case TrendDirection.NotComputable:
                    DrawCenteredDisplayText(dc, "?", BoldClockTypeface, brush, new MediaRect(0, 18, DesignSize, 14), 14, 10, false);
                    break;
                case TrendDirection.RateOutOfRange:
                    DrawCenteredDisplayText(dc, "!", BoldClockTypeface, brush, new MediaRect(0, 18, DesignSize, 14), 14, 10, false);
                    break;
            }
        }

        private static void DrawCenteredVectorArrow(
            DrawingContext dc,
            MediaPoint start,
            MediaPoint end,
            Brush brush,
            double shaftWidth,
            double headLength,
            double headWidth)
        {
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length <= 0.001)
            {
                return;
            }

            double ux = dx / length;
            double uy = dy / length;
            double px = -uy;
            double py = ux;

            var baseCenter = new MediaPoint(end.X - (ux * headLength), end.Y - (uy * headLength));
            var leftCorner = new MediaPoint(baseCenter.X + (px * headWidth * 0.5), baseCenter.Y + (py * headWidth * 0.5));
            var rightCorner = new MediaPoint(baseCenter.X - (px * headWidth * 0.5), baseCenter.Y - (py * headWidth * 0.5));

            double halfShaft = shaftWidth * 0.5;
            double minX = Math.Min(Math.Min(start.X - halfShaft, end.X), Math.Min(leftCorner.X, rightCorner.X));
            double maxX = Math.Max(Math.Max(start.X + halfShaft, end.X), Math.Max(leftCorner.X, rightCorner.X));
            double shiftX = (DesignSize * 0.5) - ((minX + maxX) * 0.5);

            DrawVectorArrow(
                dc,
                new MediaPoint(start.X + shiftX, start.Y),
                new MediaPoint(end.X + shiftX, end.Y),
                brush,
                shaftWidth,
                headLength,
                headWidth);
        }

        private static void DrawVectorArrow(
            DrawingContext dc,
            MediaPoint start,
            MediaPoint end,
            Brush brush,
            double shaftWidth,
            double headLength,
            double headWidth)
        {
            double dx = end.X - start.X;
            double dy = end.Y - start.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (length <= 0.001)
            {
                return;
            }

            double ux = dx / length;
            double uy = dy / length;
            double px = -uy;
            double py = ux;

            var shaftEnd = new MediaPoint(end.X - (ux * headLength * 0.65), end.Y - (uy * headLength * 0.65));
            var baseCenter = new MediaPoint(end.X - (ux * headLength), end.Y - (uy * headLength));
            var leftCorner = new MediaPoint(baseCenter.X + (px * headWidth * 0.5), baseCenter.Y + (py * headWidth * 0.5));
            var rightCorner = new MediaPoint(baseCenter.X - (px * headWidth * 0.5), baseCenter.Y - (py * headWidth * 0.5));

            var pen = new Pen(brush, shaftWidth)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Flat
            };
            pen.Freeze();
            dc.DrawLine(pen, start, shaftEnd);

            var head = new StreamGeometry();
            using (StreamGeometryContext ctx = head.Open())
            {
                ctx.BeginFigure(end, isFilled: true, isClosed: true);
                ctx.LineTo(leftCorner, isStroked: false, isSmoothJoin: false);
                ctx.LineTo(rightCorner, isStroked: false, isSmoothJoin: false);
            }
            head.Freeze();
            dc.DrawGeometry(brush, null, head);
        }

        private static DrawingColor GetGlucoseColor(double sgvMgDl, Settings settings, bool isStale)
        {
            if (isStale)
            {
                return settings.IconTheme == IconTheme.Light ? DrawingColor.FromArgb(90, 90, 90) : DrawingColor.LightGray;
            }

            if (sgvMgDl <= settings.LowThreshold)
            {
                return settings.IconTheme == IconTheme.Light ? DrawingColor.FromArgb(196, 43, 28) : DrawingColor.FromArgb(255, 92, 92);
            }

            if (sgvMgDl >= settings.HighThreshold)
            {
                return settings.IconTheme == IconTheme.Light ? DrawingColor.FromArgb(194, 102, 0) : DrawingColor.FromArgb(255, 196, 61);
            }

            return settings.IconTheme == IconTheme.Light ? DrawingColor.FromArgb(24, 24, 24) : DrawingColor.White;
        }

        private static MediaColor ToMediaColor(DrawingColor color)
        {
            return MediaColor.FromArgb(color.A, color.R, color.G, color.B);
        }

        private static DrawingIcon RenderVisualToIcon(DrawingVisual visual, int iconSize)
        {
            var rtb = new RenderTargetBitmap(iconSize, iconSize, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);

            int stride = iconSize * 4;
            byte[] pixels = new byte[stride * iconSize];
            rtb.CopyPixels(pixels, stride, 0);

            // Convert premultiplied Pbgra32 to straight-alpha BGRA for the 32bpp ICO XOR mask.
            for (int i = 0; i < pixels.Length; i += 4)
            {
                byte a = pixels[i + 3];
                if (a > 0 && a < 255)
                {
                    pixels[i] = (byte)Math.Min(255, (pixels[i] * 255 + (a / 2)) / a);
                    pixels[i + 1] = (byte)Math.Min(255, (pixels[i + 1] * 255 + (a / 2)) / a);
                    pixels[i + 2] = (byte)Math.Min(255, (pixels[i + 2] * 255 + (a / 2)) / a);
                }
            }

            int andRowBytes = ((iconSize + 31) / 32) * 4;
            int xorSize = stride * iconSize;
            int andSize = andRowBytes * iconSize;
            int imageSize = 40 + xorSize + andSize;

            using var ms = new MemoryStream(22 + imageSize);
            using var writer = new BinaryWriter(ms);

            // ICONDIR
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)1);

            // ICONDIRENTRY
            writer.Write((byte)(iconSize >= 256 ? 0 : iconSize));
            writer.Write((byte)(iconSize >= 256 ? 0 : iconSize));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write((uint)imageSize);
            writer.Write((uint)22);

            // BITMAPINFOHEADER
            writer.Write((uint)40);
            writer.Write(iconSize);
            writer.Write(iconSize * 2);
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write((uint)0);
            writer.Write((uint)(xorSize + andSize));
            writer.Write(0);
            writer.Write(0);
            writer.Write((uint)0);
            writer.Write((uint)0);

            // XOR mask (bottom-up 32bpp BGRA)
            for (int y = iconSize - 1; y >= 0; y--)
            {
                writer.Write(pixels, y * stride, stride);
            }

            // AND mask (zeroed)
            writer.Write(new byte[andSize]);

            writer.Flush();
            ms.Position = 0;
            return new DrawingIcon(ms);
        }
    }
}
