using System.ComponentModel;
using System.Windows.Forms;

namespace Azimuth
{
    // The toolbar host uses a different native ComboBox from ThemeComboBox.
    // Keep owner drawing stable so changing the theme never changes its handle.
    [ToolboxItem(false)]
    public class ThemeToolStripComboBox : ToolStripComboBox
    {
        private ThemePalette palette;
        private readonly ThemeControlBorder arrowBorder;
        internal ThemePalette ActivePalette
        {
            get => palette;
            set { palette = value; arrowBorder?.Refresh(); ComboBox.Invalidate(); }
        }

        internal ThemePalette ArrowPalette => ThemeArrowPainter.ForControl(ComboBox, palette);

        public ThemeToolStripComboBox()
        {
            ComboBox.DrawMode = DrawMode.OwnerDrawFixed;
            ComboBox.DrawItem += DrawSection;
            arrowBorder = new ThemeControlBorder(ComboBox, () => ArrowPalette);
        }

        private void DrawSection(object sender, DrawItemEventArgs e)
        {
            ThemeComboBox.DrawChoiceItem(ComboBox, e, palette);
        }
    }
}
