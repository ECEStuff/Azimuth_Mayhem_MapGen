using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Azimuth
{
    // Glyph geometry is shared across themes. Native controls still own hit testing and input.
    internal static class ThemeArrowPainter
    {
        internal static ThemePalette ResolvePalette(ThemePalette active, bool nativeRequired)
        {
            return nativeRequired || (active != null && active.HighContrast)
                ? null : active ?? ThemePalette.LightChoices;
        }

        internal static ThemePalette ForControl(Control control, ThemePalette active)
        {
            return ResolvePalette(active, LicenseManager.UsageMode == LicenseUsageMode.Designtime ||
                (control.Site != null && control.Site.DesignMode) || SystemInformation.HighContrast);
        }

        internal static Color GlyphColor(ThemePalette p, bool enabled, bool pressed)
        {
            return !enabled ? p.Muted : pressed ? p.SelectionText : p.Text;
        }

        // A compact, open chevron for a dropdown, modeled on the Windows Light appearance.
        internal static void DrawChevron(Graphics g, Rectangle r, Color color)
        {
            if (r.Width < 5 || r.Height < 5) return;
            int stroke = Math.Max(1, (int)Math.Round(g.DpiX / 96f));
            int half = Math.Min((r.Width - stroke - 2) / 2, Math.Max(1, (int)Math.Round(3 * g.DpiX / 96f)));
            int depth = Math.Min(r.Height - stroke - 2, Math.Max(2, (int)Math.Round(3 * g.DpiY / 96f)));
            if (half < 1 || depth < 1) return;
            int x = r.Left + (r.Width - 1) / 2;
            int y = r.Top + (r.Height - depth - 1) / 2;
            var old = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.None;
                g.PixelOffsetMode = PixelOffsetMode.None;
                g.SetClip(r, CombineMode.Intersect);
                using (var pen = new Pen(color, stroke))
                    g.DrawLines(pen, new[] { new Point(x - half, y), new Point(x, y + depth), new Point(x + half, y) });
            }
            finally { g.Restore(old); }
        }

        // Mirrored filled triangles for the much shorter numeric spin buttons.
        internal static void DrawSpinArrow(Graphics g, Rectangle r, Color color, bool up)
        {
            if (r.Width < 3 || r.Height < 3) return;
            int half = Math.Min((r.Width - 3) / 2, Math.Max(1, (int)Math.Round(2 * g.DpiX / 96f)));
            int height = Math.Min(r.Height - 2, Math.Max(2, (int)Math.Round(3 * g.DpiY / 96f)));
            if (half < 1 || height < 2) return;
            int x = r.Left + (r.Width - 1) / 2;
            int y = r.Top + (r.Height - height) / 2;
            using (var brush = new SolidBrush(color))
                for (int row = 0; row < height; row++)
                {
                    int width = (int)Math.Round(half * row / (double)(height - 1));
                    g.FillRectangle(brush, x - width, y + (up ? row : height - row - 1), width * 2 + 1, 1);
                }
        }
    }
}
