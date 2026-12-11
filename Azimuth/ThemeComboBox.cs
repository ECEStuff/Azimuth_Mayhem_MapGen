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
        private ThemePalette palette;
        private readonly ThemeControlBorder arrowBorder;
        internal ThemePalette ActivePalette
        {
            get => palette;
            set { palette = value; arrowBorder?.Refresh(); Invalidate(); }
        }
        internal ThemePalette ArrowPalette => ThemeArrowPainter.ForControl(this, palette);

        public ThemeComboBox()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            // Keep one arrow-face hook through Light/Dark transitions and handle recreation.
            arrowBorder = new ThemeControlBorder(this, () => ArrowPalette);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            DrawChoiceItem(this, e, ActivePalette);
            base.OnDrawItem(e);
        }

        // Focus and a selected popup row are different states.
		// The closed field keeps its normal surface; the keyboard focus cue remains independent.
        internal static bool ShowSelectionAccent(DrawItemState state, bool neutralClosedFace, bool disabled)
        {
            return !disabled && (state & DrawItemState.Selected) != 0 &&
                (!neutralClosedFace || (state & DrawItemState.ComboBoxEdit) == 0);
        }

        internal static void DrawChoiceItem(ComboBox combo, DrawItemEventArgs e, ThemePalette p)
        {
            bool disabled = !combo.Enabled || (e.State & DrawItemState.Disabled) != 0;
            bool collapsed = (e.State & DrawItemState.ComboBoxEdit) != 0;
            bool nativeRequired = SystemInformation.HighContrast || (p != null && p.HighContrast);
            bool neutralClosedFace = !nativeRequired && combo.DropDownStyle == ComboBoxStyle.DropDownList;
            bool accent = ShowSelectionAccent(e.State, neutralClosedFace, disabled);
            bool neutral = neutralClosedFace && collapsed;
            Color back, fore;
            if (nativeRequired)
            {
                back = accent ? SystemColors.Highlight : SystemColors.Window;
                fore = disabled ? SystemColors.GrayText : accent ? SystemColors.HighlightText : SystemColors.WindowText;
            }
            else if (p != null)
            {
                back = accent ? p.Selection : p.Input;
                fore = disabled ? p.Muted : accent ? p.SelectionText : p.Text;
            }
            else if (neutral)
            {
                back = combo.BackColor;
                fore = disabled ? SystemColors.GrayText : combo.ForeColor;
            }
            else
            {
                back = e.BackColor;
                fore = disabled ? SystemColors.GrayText : e.ForeColor;
            }
            using (var brush = new SolidBrush(back)) e.Graphics.FillRectangle(brush, e.Bounds);
            string text = e.Index >= 0 && e.Index < combo.Items.Count ? combo.GetItemText(combo.Items[e.Index]) : combo.Text;
            TextRenderer.DrawText(e.Graphics, text, combo.Font, e.Bounds, fore,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (!disabled && (e.State & DrawItemState.Focus) != 0 && (e.State & DrawItemState.NoFocusRect) == 0)
                ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds, fore, back);
        }

    }
}
