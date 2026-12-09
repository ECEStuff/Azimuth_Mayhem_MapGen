using System.ComponentModel;
using System.Windows.Forms;

namespace Azimuth
{
    [ToolboxItem(false)]
    public class ThemeRadioButton : RadioButton
    {
        internal ThemePalette ActivePalette { get; set; }

        protected override void OnMouseEnter(System.EventArgs e)
        {
            base.OnMouseEnter(e);
            if (ActivePalette != null && !ActivePalette.HighContrast) Invalidate();
        }

        protected override void OnMouseLeave(System.EventArgs e)
        {
            base.OnMouseLeave(e);
            if (ActivePalette != null && !ActivePalette.HighContrast) Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var p = ActivePalette;
            // Current designer controls use the standard glyph layout. 
			// Keep native rendering for button-style or nonstandard alignments.
            if (p == null || p.HighContrast || Appearance != Appearance.Normal ||
                CheckAlign != System.Drawing.ContentAlignment.MiddleLeft || Image != null ||
                FlatStyle == FlatStyle.System)
            {
                base.OnPaint(e);
                return;
            }
            ThemeChoicePainter.Draw(e.Graphics, this, p, true, Checked ? CheckState.Checked : CheckState.Unchecked, ShowKeyboardCues);
            if (Focused && ShowFocusCues && Enabled)
            {
                var bounds = ClientRectangle;
                bounds.Inflate(-1, -1);
                if (bounds.Width > 0 && bounds.Height > 0)
                    ControlPaint.DrawFocusRectangle(e.Graphics, bounds, p.Text, BackColor);
            }
        }
    }
}
