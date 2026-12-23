using NightscoutClientDotNet.Models;
using NightscoutClientDotNet.Models.Enums;
using NightscoutTrayWatcher.Models;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

namespace NightscoutTrayWatcher.Utils
{
    internal static class NightscoutUtils
    {
        private const float DesignSize = 32f;
        private const int SmCxSmIcon = 49;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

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

            int iconSize = GetTrayIconSize();
            using var bitmap = CreateConfiguredBitmap(iconSize, out Graphics graphics);
            using (graphics)
            {
                DrawCenteredVectorText(
                    graphics,
                    text,
                    textColor,
                    new RectangleF(0f, 0f, DesignSize, 18f),
                    maxEmSize: 22f,
                    minEmSize: 11f,
                    fontStyle: FontStyle.Bold,
                    strikeout: isStale);

                DrawTrendArrow(graphics, entry.TrendDirection, textColor);
            }

            return BitmapToIcon(bitmap);
        }

        public static Icon CreateStatusIcon(string symbol, Color color)
        {
            int iconSize = GetTrayIconSize();
            using var bitmap = CreateConfiguredBitmap(iconSize, out Graphics graphics);
            using (graphics)
            {
                DrawCenteredVectorText(
                    graphics,
                    symbol,
                    color,
                    new RectangleF(1f, 1f, DesignSize - 2f, DesignSize - 2f),
                    maxEmSize: 24f,
                    minEmSize: 12f,
                    fontStyle: FontStyle.Bold,
                    strikeout: false);
            }

            return BitmapToIcon(bitmap);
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

        private static Bitmap CreateConfiguredBitmap(int iconSize, out Graphics graphics)
        {
            var bitmap = new Bitmap(iconSize, iconSize, PixelFormat.Format32bppArgb);
            graphics = Graphics.FromImage(bitmap);
            graphics.Clear(Color.Transparent);
            graphics.CompositingQuality = CompositingQuality.HighQuality;
            graphics.SmoothingMode = SmoothingMode.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            float scale = iconSize / DesignSize;
            graphics.ScaleTransform(scale, scale);

            return bitmap;
        }

        private static void DrawCenteredVectorText(
            Graphics graphics,
            string text,
            Color color,
            RectangleF targetBounds,
            float maxEmSize,
            float minEmSize,
            FontStyle fontStyle,
            bool strikeout)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            using var fontFamily = new FontFamily("Segoe UI");
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                FormatFlags = StringFormatFlags.NoWrap
            };

            using var path = new GraphicsPath();
            float emSize = maxEmSize;

            while (emSize >= minEmSize)
            {
                path.Reset();
                path.AddString(text, fontFamily, (int)fontStyle, emSize, PointF.Empty, format);
                RectangleF bounds = path.GetBounds();
                if (bounds.Width <= targetBounds.Width - 1f && bounds.Height <= targetBounds.Height - 1f)
                {
                    break;
                }

                emSize -= 0.5f;
            }

            RectangleF finalBounds = path.GetBounds();
            if (finalBounds.Width <= 0f || finalBounds.Height <= 0f)
            {
                return;
            }

            float offsetX = targetBounds.X + ((targetBounds.Width - finalBounds.Width) * 0.5f) - finalBounds.X;
            float offsetY = targetBounds.Y + ((targetBounds.Height - finalBounds.Height) * 0.5f) - finalBounds.Y;

            using var matrix = new Matrix();
            matrix.Translate(offsetX, offsetY);
            path.Transform(matrix);

            using var brush = new SolidBrush(color);
            graphics.FillPath(brush, path);

            if (strikeout)
            {
                RectangleF drawnBounds = path.GetBounds();
                float midY = drawnBounds.Y + (drawnBounds.Height * 0.5f);
                using var pen = new Pen(color, 1.8f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                graphics.DrawLine(pen, drawnBounds.Left - 1f, midY, drawnBounds.Right + 1f, midY);
            }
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
                    DrawCenteredVectorText(graphics, "?", color, new RectangleF(0f, 18f, DesignSize, 14f), 14f, 10f, FontStyle.Bold, false);
                    break;
                case TrendDirection.RateOutOfRange:
                    DrawCenteredVectorText(graphics, "!", color, new RectangleF(0f, 18f, DesignSize, 14f), 14f, 10f, FontStyle.Bold, false);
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
