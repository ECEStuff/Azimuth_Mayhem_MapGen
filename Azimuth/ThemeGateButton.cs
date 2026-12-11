using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Gate existence is independent of the palette. Keep native button input and focus behavior.
    [ToolboxItem(false)]
    public class ThemeGateButton : Button
    {
        private bool gateExists;
        private ThemePalette activePalette;

        public ThemeGateButton()
        {
            FlatStyle = FlatStyle.Flat;
            UseVisualStyleBackColor = false;
            FlatAppearance.BorderSize = 1;
            UpdateColors();
        }

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        internal bool GateExists
        {
            get => gateExists;
            set { if (gateExists == value) return; gateExists = value; UpdateColors(); }
        }

        internal ThemePalette ActivePalette
        {
            get => activePalette;
            set { activePalette = value; UpdateColors(); }
        }

        private void UpdateColors()
        {
            bool highContrast = activePalette != null && activePalette.HighContrast;
            bool dark = activePalette != null && !highContrast;
            Color fill = highContrast ? (gateExists ? SystemColors.Highlight : SystemColors.Control)
                : gateExists ? (dark ? activePalette.Selection : ThemePalette.LightAccent)
                : dark ? Color.FromArgb(85, 85, 85) : Color.FromArgb(181, 181, 181);
            BackColor = fill;
            ForeColor = highContrast ? (gateExists ? SystemColors.HighlightText : SystemColors.ControlText)
                : dark ? activePalette.Text : SystemColors.ControlText;
            FlatAppearance.BorderColor = highContrast ? SystemColors.WindowText
                : !gateExists ? Color.FromArgb(128, 128, 128) : fill;
            // Keep hover/press feedback without making an absent gate look connected.
            FlatAppearance.MouseOverBackColor = highContrast ? fill : ControlPaint.Light(fill, 0.15f);
            FlatAppearance.MouseDownBackColor = highContrast ? fill : ControlPaint.Dark(fill, 0.15f);
            Invalidate();
        }
    }
}
