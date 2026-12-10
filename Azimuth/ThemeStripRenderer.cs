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
            if (e.Item.GetCurrentParent() is ToolStripOverflow)
                selected = OverflowItemHighlighted(e.Item);
            e.TextColor = !e.Item.Enabled ? p.Muted : selected ? p.SelectionText : e.Item.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            bool selected = e.Item.GetCurrentParent() is ToolStripOverflow
                ? OverflowItemHighlighted(e.Item) : e.Item.Selected;
            e.ArrowColor = !e.Item.Enabled ? p.Muted : selected ? p.SelectionText : p.Text;
            base.OnRenderArrow(e);
        }

        private static bool OverflowItemHighlighted(ToolStripItem item)
        {
            return item.Enabled && (item.Selected || item.Pressed ||
                (item is ToolStripButton button && button.Checked));
        }

        private void DrawOverflowItemBackground(ToolStripItemRenderEventArgs e)
        {
            // Native toolbar items can retain a light button surface after reparenting.
            // Use the same palette for the surface, text and selection in the popup.
            Rectangle bounds = new Rectangle(Point.Empty, e.Item.Size);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            bool highlighted = OverflowItemHighlighted(e.Item);
            using (var fill = new SolidBrush(highlighted ? p.Selection : p.Panel))
                e.Graphics.FillRectangle(fill, bounds);
            if (highlighted)
                using (var outline = new Pen(p.HighContrast ? p.SelectionText : p.Border))
                    e.Graphics.DrawRectangle(outline, 0, 0, bounds.Width - 1, bounds.Height - 1);
        }

        protected override void OnRenderDropDownButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.GetCurrentParent() is ToolStripOverflow)
                DrawOverflowItemBackground(e);
            else
                base.OnRenderDropDownButtonBackground(e);
        }

        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.GetCurrentParent() is ToolStripOverflow)
            {
                DrawOverflowItemBackground(e);
                return;
            }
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
