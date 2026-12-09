using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // The toolbar host uses a different native ComboBox from ThemeComboBox.
    // Keep owner drawing stable so changing the theme never changes its handle.
    [ToolboxItem(false)]
    public class ThemeToolStripComboBox : ToolStripComboBox
    {
        private ThemePalette palette;
        internal ThemePalette ActivePalette
        {
            get => palette;
            set { palette = value; ComboBox.Invalidate(); }
        }

        public ThemeToolStripComboBox()
        {
            ComboBox.DrawMode = DrawMode.OwnerDrawFixed;
            ComboBox.DrawItem += DrawSection;
        }

        private void DrawSection(object sender, DrawItemEventArgs e)
        {
            bool disabled = !Enabled || (e.State & DrawItemState.Disabled) != 0;
            bool collapsed = (e.State & DrawItemState.ComboBoxEdit) != 0;
            var p = palette;
            bool dark = p != null && !p.HighContrast;
            bool accent = ShowSelectionAccent(e.State, dark, disabled);
            Color back = dark ? accent ? p.Selection : p.Input : e.BackColor;
            Color fore = dark ? disabled ? p.Muted : accent ? p.SelectionText : p.Text
                : disabled ? SystemColors.GrayText : e.ForeColor;
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            string text = e.Index >= 0 && e.Index < Items.Count ? ComboBox.GetItemText(Items[e.Index]) : Text;
            TextRenderer.DrawText(e.Graphics, text, Font, e.Bounds, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!disabled)
            {
                if (dark && collapsed && (e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
                    ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, p.Muted, p.Input);
                else if (!dark || !collapsed) e.DrawFocusRectangle();
            }
        }

        internal static bool ShowSelectionAccent(DrawItemState state, bool dark, bool disabled)
        {
            return !disabled && (state & DrawItemState.Selected) != 0 &&
                (!dark || (state & DrawItemState.ComboBoxEdit) == 0);
        }
    }
}
