using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // A non-interactive sector symbol, not a disabled checkbox.
    [ToolboxItem(false)]
    public class ThemeSectorMarker : Control
    {
        private ThemePalette activePalette;

        public ThemeSectorMarker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.Graphic;
            Size = new Size(14, 14);
        }

        internal ThemePalette ActivePalette
        {
            get => activePalette;
            set { activePalette = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            DrawMarker(e.Graphics, ClientRectangle, activePalette);
        }

        internal static void DrawMarker(Graphics graphics, Rectangle bounds, ThemePalette palette)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            bool highContrast = palette != null && palette.HighContrast;
            Color fill = highContrast ? SystemColors.Control : palette == null ? Color.FromArgb(221, 221, 221) : palette.Button;
            Color outline = highContrast ? SystemColors.WindowText : palette == null ? Color.FromArgb(128, 128, 128) : Color.FromArgb(153, 153, 153);
            using (var brush = new SolidBrush(fill)) graphics.FillRectangle(brush, bounds);
            using (var pen = new Pen(outline)) graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
    }
}
