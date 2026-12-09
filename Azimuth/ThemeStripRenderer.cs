using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    internal sealed class ThemeStripRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette p;
        internal ThemeStripRenderer(ThemePalette palette) : base(new ThemeStripColors(palette))
        {
            p = palette;
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            bool selected = e.Item.Selected || (e.Item is ToolStripButton button && button.Checked);
            e.TextColor = !e.Item.Enabled ? p.Muted : selected ? p.SelectionText : e.Item.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = !e.Item.Enabled ? p.Muted : e.Item.Selected ? p.SelectionText : p.Text;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item is ToolStripButton button && button.Checked)
            {
                var rect = new Rectangle(Point.Empty, button.Size);
                rect.Inflate(-1, -1);
                if (rect.Width <= 0 || rect.Height <= 0) return;
                using (var fill = new SolidBrush(p.Selection)) e.Graphics.FillRectangle(fill, rect);
                using (var outline = new Pen(p.HighContrast ? p.SelectionText : p.Border)) e.Graphics.DrawRectangle(outline, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                return;
            }
            base.OnRenderButtonBackground(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            // A native black check image is difficult to see on a dark menu.
            var r = e.ImageRectangle;
            using (var pen = new Pen(p.SelectionText, 2f))
            {
                using (var fill = new SolidBrush(p.Selection)) e.Graphics.FillRectangle(fill, r);
                e.Graphics.DrawLines(pen, new[] { new Point(r.Left + r.Width / 5, r.Top + r.Height / 2),
                    new Point(r.Left + r.Width * 2 / 5, r.Top + r.Height * 3 / 4),
                    new Point(r.Left + r.Width * 4 / 5, r.Top + r.Height / 4) });
            }
        }
    }
}
