using System;
using System.Drawing;
using System.Drawing.Drawing2D;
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

        internal bool UsesOpaqueToolbarBackground => !p.HighContrast;

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            if (UsesOpaqueToolbarBackground && e.ToolStrip is ThemeToolStrip && e.ToolStrip.BackgroundImage == null)
            {
                // A dark docked toolbar must initialize its entire background before item painting, including unused space and space under hosted controls.
                using (var fill = new SolidBrush(p.Panel))
                    e.Graphics.FillRectangle(fill, e.AffectedBounds);
                return;
            }
            base.OnRenderToolStripBackground(e);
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
            Color mark = !e.Item.Enabled ? p.Muted : e.Item.Selected ? p.SelectionText
                : p.HighContrast ? p.Text : p.Selection;
            DrawMenuCheck(e.Graphics, e.ImageRectangle, mark);
        }

        // Menus use a bare checkmark, not a second checkbox surface.
        // The same shape is used by the native-looking Light renderer.
        internal static void DrawMenuCheck(Graphics graphics, Rectangle bounds, Color color)
        {
            int size = Math.Min(bounds.Width, bounds.Height);
            if (size < 5) return;
            float x = bounds.Left + (bounds.Width - size) / 2f;
            float y = bounds.Top + (bounds.Height - size) / 2f;
            var state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(color, Math.Max(1.4f, size * .13f)))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    graphics.DrawLines(pen, new[] {
                        new PointF(x + size * .24f, y + size * .51f),
                        new PointF(x + size * .43f, y + size * .70f),
                        new PointF(x + size * .77f, y + size * .30f) });
                }
            }
            finally { graphics.Restore(state); }
        }
    }
}
