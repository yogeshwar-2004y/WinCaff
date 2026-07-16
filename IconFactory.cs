using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Caffeine
{
    /// <summary>
    /// Generates the tray icons at runtime with GDI+ instead of shipping .ico
    /// binaries. This keeps the whole app as plain source (nothing to embed,
    /// nothing to go stale), and lets the icon automatically match the current
    /// taskbar theme (light vs dark) and the two states Caffeine cares about:
    ///   - "full" cup + steam  -> active / preventing sleep
    ///   - "empty" outline cup -> inactive
    ///
    /// If you'd rather ship hand-drawn artwork instead, replace the body of
    /// CreateCupIcon with Icon.ExtractAssociatedIcon(...) or load embedded
    /// .ico resources (see README "Using your own icons" section).
    /// </summary>
    internal static class IconFactory
    {
        public static Icon CreateCupIcon(bool full)
        {
            bool darkTaskbar = IsTaskbarDark();
            Color glyphColor = darkTaskbar ? Color.WhiteSmoke : Color.Black;
            Color coffeeFill = Color.FromArgb(109, 66, 27); // Coffee brown.

            const int size = 32;
            using var bitmap = new Bitmap(size, size);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                using var outlinePen = new Pen(glyphColor, 2f);

                // Cup body (rounded rectangle).
                var cupRect = new RectangleF(6, 12, 16, 14);
                using (GraphicsPath cupPath = RoundedRect(cupRect, 3))
                {
                    if (full)
                    {
                        using var fillBrush = new SolidBrush(coffeeFill);
                        g.FillPath(fillBrush, cupPath);
                    }
                    g.DrawPath(outlinePen, cupPath);
                }

                // Handle.
                g.DrawArc(outlinePen, 20, 15, 8, 9, -90, 180);

                // Saucer line.
                g.DrawLine(outlinePen, 4, 27, 26, 27);

                if (full)
                {
                    using var steamPen = new Pen(glyphColor, 1.5f);
                    DrawSteamWisp(g, steamPen, 10, 9);
                    DrawSteamWisp(g, steamPen, 16, 9);
                }
            }

            IntPtr hIcon = bitmap.GetHicon();
            try
            {
                // Icon.FromHandle wraps the HICON; Clone() copies it into a fully
                // managed Icon so we can safely destroy the original handle below
                // without invalidating the Icon we return.
                using Icon temp = Icon.FromHandle(hIcon);
                return (Icon)temp.Clone();
            }
            finally
            {
                NativeMethods.DestroyIcon(hIcon);
            }
        }

        private static void DrawSteamWisp(Graphics g, Pen pen, float x, float yTop)
        {
            using var path = new GraphicsPath();
            path.AddBezier(x, yTop + 8, x - 2, yTop + 5, x + 2, yTop + 3, x, yTop);
            g.DrawPath(pen, path);
        }

        private static GraphicsPath RoundedRect(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Reads the current Windows taskbar theme (dark vs light) from the registry.</summary>
        public static bool IsTaskbarDark()
        {
            const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(keyPath);
                object? value = key?.GetValue("SystemUsesLightTheme");
                if (value is int intValue)
                {
                    return intValue == 0; // 0 = dark taskbar, 1 = light taskbar.
                }
            }
            catch
            {
                // Ignore; fall back to the Windows default (dark taskbar).
            }
            return true;
        }
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }
}
