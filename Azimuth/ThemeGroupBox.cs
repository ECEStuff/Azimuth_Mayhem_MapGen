using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Keep the designer-backed GroupBox and its normal child layout.
    [ToolboxItem(false)]
    public class ThemeGroupBox : GroupBox
    {
        internal ThemePalette ActivePalette { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            var p = ActivePalette;
            if (p == null || p.HighContrast) { base.OnPaint(e); return; }
            if (ClientSize.Width < 2 || ClientSize.Height < 2) return;
            int inset = Math.Max(1, (int)Math.Round(e.Graphics.DpiX / 96f * 8));
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            if (!ShowKeyboardCues) flags |= TextFormatFlags.HidePrefix;
            bool rtl = RightToLeft == RightToLeft.Yes;
            if (rtl) flags |= TextFormatFlags.RightToLeft | TextFormatFlags.Right;
            Size measured = TextRenderer.MeasureText(e.Graphics, Text, Font, new Size(int.MaxValue, Font.Height), flags);
            int captionWidth = string.IsNullOrEmpty(Text) ? 0 : Math.Min(measured.Width, Math.Max(0, Width - inset * 2));
            int top = Math.Min(Height - 1, Font.Height / 2);
            int left = rtl ? Width - inset - captionWidth : inset;
            using (var pen = new Pen(p.Border))
            {
                e.Graphics.DrawLine(pen, 0, top, 0, Height - 1);
                e.Graphics.DrawLine(pen, 0, Height - 1, Width - 1, Height - 1);
                e.Graphics.DrawLine(pen, Width - 1, Height - 1, Width - 1, top);
                if (captionWidth == 0) e.Graphics.DrawLine(pen, 0, top, Width - 1, top);
                else
                {
                    e.Graphics.DrawLine(pen, 0, top, left, top);
                    e.Graphics.DrawLine(pen, left + captionWidth, top, Width - 1, top);
                }
            }
            if (captionWidth > 0)
                TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(left, 0, captionWidth, Font.Height),
                    Enabled ? ForeColor : p.Muted, flags);
        }
    }
}
