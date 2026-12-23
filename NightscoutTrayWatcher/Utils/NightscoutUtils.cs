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

            string arrow = entry.Arrow;
            bool isStale = entry.MinutesAgo > settings.StaleMinutes;

            Color textColor = GetGlucoseColor(entry.Sgv, settings, isStale);
            FontStyle fontStyle = isStale ? FontStyle.Strikeout : FontStyle.Bold;

            using var bitmap = new Bitmap(IconSize, IconSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using var brush = new SolidBrush(textColor);
                using var valueFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Near
                };
                using var arrowFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Far
                };

                float valueFontSize = text.Length >= 4 ? 13f : (text.Length == 3 ? 15f : 17f);
                using var valueFont = new Font("Segoe UI", valueFontSize, fontStyle, GraphicsUnit.Pixel);
                graphics.DrawString(text, valueFont, brush, new RectangleF(0, -1, IconSize, 20), valueFormat);

                if (!string.IsNullOrEmpty(arrow))
                {
                    using var arrowFont = new Font("Segoe UI Symbol", 15f, FontStyle.Bold, GraphicsUnit.Pixel);
                    graphics.DrawString(arrow, arrowFont, brush, new RectangleF(0, 12, IconSize, 20), arrowFormat);
                }
            }

            return BitmapToIcon(bitmap);
        }

        public static Icon CreateStatusIcon(string symbol, Color color)
        {
            using var bitmap = new Bitmap(IconSize, IconSize, PixelFormat.Format32bppArgb);
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.Transparent);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                using var brush = new SolidBrush(color);
                using var font = new Font("Segoe UI", 18f, FontStyle.Bold, GraphicsUnit.Pixel);
                using var format = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                graphics.DrawString(symbol, font, brush, new RectangleF(0, 0, IconSize, IconSize), format);
            }

            return BitmapToIcon(bitmap);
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
