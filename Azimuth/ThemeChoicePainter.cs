using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Azimuth
{
    // Shared glyph rendering only. Native ButtonBase subclasses retain their checked state, automatic radio grouping, accessibility and input events.
    internal static class ThemeChoicePainter
    {
        internal static void Draw(Graphics g, ButtonBase control, ThemePalette p,
            bool radio, CheckState state, bool keyboardCues)
        {
            Rectangle bounds = control.ClientRectangle;
            if (bounds.Width < 2 || bounds.Height < 2) return;
            if (control.BackColor.A == 255)
                using (var background = new SolidBrush(control.BackColor)) g.FillRectangle(background, bounds);
            bool rtl = control.RightToLeft == RightToLeft.Yes;
            bool enabled = control.Enabled;
            int glyphSize = Math.Min(Math.Min(bounds.Width - 1, bounds.Height - 1),
                Math.Max(9, (int)Math.Round(13 * g.DpiX / 96f)));
            int margin = Math.Max(1, (int)Math.Round(g.DpiX / 96f));
            int gap = Math.Max(2, (int)Math.Round(2 * g.DpiX / 96f));
            var glyph = new Rectangle(rtl ? bounds.Right - glyphSize - margin : bounds.Left + margin,
                bounds.Top + (bounds.Height - glyphSize) / 2, glyphSize, glyphSize);
            bool hover = enabled && control.IsHandleCreated && control.Visible &&
                bounds.Contains(control.PointToClient(Control.MousePosition));
            bool pressed = hover && control.Capture && (Control.MouseButtons & MouseButtons.Left) != 0;
            DrawGlyph(g, glyph, p, radio, state, enabled, hover, pressed);
            Rectangle text = rtl ? Rectangle.FromLTRB(bounds.Left, bounds.Top, Math.Max(bounds.Left, glyph.Left - gap), bounds.Bottom)
                : Rectangle.FromLTRB(Math.Min(bounds.Right, glyph.Right + gap), bounds.Top, bounds.Right, bounds.Bottom);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding;
            if (rtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            if (!keyboardCues) flags |= TextFormatFlags.HidePrefix;
            Color foreground = enabled ? control.ForeColor : p.Muted;
            if (text.Width > 0 && !string.IsNullOrEmpty(control.Text))
                TextRenderer.DrawText(g, control.Text, control.Font, text, foreground, flags);
        }

        internal static void DrawGlyph(Graphics g, Rectangle r, ThemePalette p, bool radio, CheckState state, bool enabled, bool hover = false, bool pressed = false)
        {
            if (r.Width < 5 || r.Height < 5) return;
            bool selected = state != CheckState.Unchecked;
            Color surface = enabled && selected ? p.Selection : enabled && pressed ? p.Window : enabled && hover ? p.Button : p.Input;
            Color outline = enabled ? hover ? p.Text : p.ControlOutline : p.Border;
            Color mark = enabled ? p.SelectionText : p.Muted;
            var old = g.Save();
            try
            {
                g.SmoothingMode = radio ? SmoothingMode.AntiAlias : SmoothingMode.None;
                var face = new Rectangle(r.X, r.Y, r.Width - 1, r.Height - 1);
                using (var fill = new SolidBrush(surface))
                using (var pen = new Pen(outline))
                {
                    if (radio) { g.FillEllipse(fill, face); g.DrawEllipse(pen, face); }
                    else { g.FillRectangle(fill, face); g.DrawRectangle(pen, face); }
                }
                if (!selected) return;
                using (var brush = new SolidBrush(mark))
                {
                    if (radio)
                    {
                        int size = Math.Max(3, r.Width / 3);
                        g.FillEllipse(brush, r.X + (r.Width - size) / 2f, r.Y + (r.Height - size) / 2f, size, size);
                    }
                    else if (state == CheckState.Indeterminate)
                        g.FillRectangle(brush, r.X + r.Width / 4, r.Y + r.Height / 2 - 1, r.Width / 2, Math.Max(2, r.Height / 6));
                    else
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        using (var tick = new Pen(mark, Math.Max(1.5f, r.Width / 7f)))
                            g.DrawLines(tick, new[] { new PointF(r.X + r.Width * .22f, r.Y + r.Height * .50f),
                                new PointF(r.X + r.Width * .43f, r.Y + r.Height * .72f),
                                new PointF(r.X + r.Width * .78f, r.Y + r.Height * .27f) });
                    }
                }
            }
            finally { g.Restore(old); }
        }
    }
}
