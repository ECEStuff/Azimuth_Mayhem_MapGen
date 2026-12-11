using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Style the outer frame and existing spin-button child without changing the numeric edit or input logic.
    [ToolboxItem(false)]
    public class ThemeNumericUpDown : NumericUpDown
    {
        private ThemePalette palette;
        internal ThemePalette ActivePalette
        {
            get => palette;
            set { palette = value; Invalidate(true); }
        }

        internal ThemePalette ArrowPalette => ThemeArrowPainter.ForControl(this, palette);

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

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // UpDownBase paints its own border in the client area, after its Paint event.
            // Replace that outline only after the native rendering has finished.
            DrawOuterBorder(e.Graphics, ClientRectangle, palette, BorderStyle);
        }

        internal static void DrawOuterBorder(Graphics g, Rectangle bounds, ThemePalette p, BorderStyle borderStyle)
        {
            if (p == null || p.HighContrast || borderStyle == BorderStyle.None ||
                bounds.Width < 2 || bounds.Height < 2) return;
            using (var pen = new Pen(p.Border))
                g.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }

        private void RefreshSpinner(Control child)
        {
            if (ArrowPalette != null) child.Invalidate();
        }

        private void PaintSpinner(object sender, PaintEventArgs e)
        {
            var p = ArrowPalette;
            if (p == null) return;
            var child = (Control)sender;
            Point mouse = child.PointToClient(Cursor.Position);
            DrawSpinner(e.Graphics, child.ClientRectangle, p, Enabled && child.Enabled,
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
            bool down = hot && pressed;
            bool light = ReferenceEquals(p, ThemePalette.LightChoices);
            Color normal = light ? (enabled ? p.Input : SystemColors.Control) : p.Button;
            using (var fill = new SolidBrush(down ? p.Selection : hot ? (light ? p.Button : p.Input) : normal))
                g.FillRectangle(fill, rect);
            ThemeArrowPainter.DrawSpinArrow(g, rect, ThemeArrowPainter.GlyphColor(p, enabled, down), up);
        }
    }
}
