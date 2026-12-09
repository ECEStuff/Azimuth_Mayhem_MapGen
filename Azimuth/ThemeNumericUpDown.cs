using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Style the existing spin-button child, not the numeric edit or its input logic.
    [ToolboxItem(false)]
    public class ThemeNumericUpDown : NumericUpDown
    {
        private ThemePalette palette;
        internal ThemePalette ActivePalette
        {
            get => palette;
            set { palette = value; Invalidate(true); }
        }

        public ThemeNumericUpDown()
        {
            foreach (Control child in Controls)
            {
                // UpDownBase contains a text editor and a spin-button child.
                if (child is TextBoxBase) continue;
                child.Paint += PaintSpinner;
                child.MouseMove += (s, e) => RefreshSpinner(child);
                child.MouseLeave += (s, e) => RefreshSpinner(child);
                child.MouseDown += (s, e) => RefreshSpinner(child);
                child.MouseUp += (s, e) => RefreshSpinner(child);
                child.MouseCaptureChanged += (s, e) => RefreshSpinner(child);
            }
        }

        private void RefreshSpinner(Control child)
        {
            if (palette != null && !palette.HighContrast) child.Invalidate();
        }

        private void PaintSpinner(object sender, PaintEventArgs e)
        {
            if (palette == null || palette.HighContrast) return;
            var child = (Control)sender;
            Point mouse = child.PointToClient(Cursor.Position);
            DrawSpinner(e.Graphics, child.ClientRectangle, palette, Enabled && child.Enabled,
                mouse, child.Capture && (Control.MouseButtons & MouseButtons.Left) != 0);
        }

        internal static void DrawSpinner(Graphics g, Rectangle bounds, ThemePalette p, bool enabled, Point mouse, bool pressed)
        {
            if (bounds.Width < 3 || bounds.Height < 4) return;
            int middle = bounds.Top + (bounds.Height + 1) / 2;
            Rectangle up = Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, middle);
            Rectangle down = Rectangle.FromLTRB(bounds.Left, middle, bounds.Right, bounds.Bottom);
            DrawButton(g, up, p, enabled, mouse, pressed, true);
            DrawButton(g, down, p, enabled, mouse, pressed, false);
            using (var border = new Pen(p.Border))
            {
                g.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
                g.DrawLine(border, bounds.Left, middle, bounds.Right - 1, middle);
            }
        }

        private static void DrawButton(Graphics g, Rectangle rect, ThemePalette p, bool enabled, Point mouse, bool pressed, bool up)
        {
            bool hot = enabled && rect.Contains(mouse);
            using (var fill = new SolidBrush(hot && pressed ? p.Selection : hot ? p.Input : p.Button))
                g.FillRectangle(fill, rect);
            int x = rect.Left + rect.Width / 2, y = rect.Top + rect.Height / 2;
            int half = Math.Max(1, Math.Min((rect.Width - 2) / 2, (int)Math.Round(3 * g.DpiX / 96f)));
            int depth = Math.Max(1, Math.Min((rect.Height - 2) / 2, (int)Math.Round(2 * g.DpiY / 96f)));
            int direction = up ? -1 : 1;
            using (var arrow = new SolidBrush(enabled ? p.Text : p.Muted))
                g.FillPolygon(arrow, new[] { new Point(x - half, y - direction * depth),
                    new Point(x + half, y - direction * depth), new Point(x, y + direction * depth) });
        }
    }
}
