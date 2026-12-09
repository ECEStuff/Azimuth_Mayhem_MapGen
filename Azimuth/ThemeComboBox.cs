using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Native selection, keyboard navigation and accessibility remain intact.
    // Use a stable owner-draw mode so theme changes do not recreate the handle.
    [ToolboxItem(false)]
    public class ThemeComboBox : ComboBox
    {
        internal ThemePalette ActivePalette { get; set; }

        public ThemeComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            var p = ActivePalette;
            bool disabled = !Enabled || (e.State & DrawItemState.Disabled) != 0;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            Color background = p == null ? e.BackColor : selected && !disabled ? p.Selection : p.Input;
            Color foreground = p == null ? (disabled ? SystemColors.GrayText : e.ForeColor)
                : disabled ? p.Muted : selected ? p.SelectionText : p.HighContrast ? SystemColors.WindowText : p.Text;
            using (var brush = new SolidBrush(background)) e.Graphics.FillRectangle(brush, e.Bounds);
            string text = e.Index >= 0 && e.Index < Items.Count ? GetItemText(Items[e.Index]) : Text;
            TextRenderer.DrawText(e.Graphics, text, Font, e.Bounds, foreground,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!disabled) e.DrawFocusRectangle();
            base.OnDrawItem(e);
        }

        // Windows can paint a disabled DropDownList with its own light background, without sending DrawItem. Cover only that non-interactive collapsed face.
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            var p = ActivePalette;
            if (m.Msg != 0x000F || p == null || p.HighContrast || Enabled ||
                DropDownStyle != ComboBoxStyle.DropDownList || !IsHandleCreated) return;
            Rectangle rect = ClientRectangle;
            if (rect.Width < 4 || rect.Height < 4) return;
            using (var g = Graphics.FromHwnd(Handle))
            using (var fill = new SolidBrush(p.Input))
            using (var border = new Pen(p.Border))
            using (var arrow = new SolidBrush(p.Muted))
            {
                g.FillRectangle(fill, rect);
                g.DrawRectangle(border, 0, 0, rect.Width - 1, rect.Height - 1);
                int arrowWidth = Math.Min(SystemInformation.VerticalScrollBarWidth, rect.Width / 2);
                bool rtl = RightToLeft == RightToLeft.Yes;
                int x = rtl ? arrowWidth / 2 : rect.Width - arrowWidth / 2;
                int y = rect.Height / 2;
                int half = Math.Max(2, Math.Min(4, arrowWidth / 4));
                g.FillPolygon(arrow, new[] { new Point(x - half, y - 2), new Point(x + half, y - 2), new Point(x, y + 2) });
                var textRect = new Rectangle(rtl ? arrowWidth + 2 : 3, 1, Math.Max(0, rect.Width - arrowWidth - 5), rect.Height - 2);
                TextRenderer.DrawText(g, Text, Font, textRect, p.Muted,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
                    (rtl ? TextFormatFlags.RightToLeft | TextFormatFlags.Right : TextFormatFlags.Left));
            }
        }
    }
}
