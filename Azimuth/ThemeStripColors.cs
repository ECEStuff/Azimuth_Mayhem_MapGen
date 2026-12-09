using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    internal sealed class ThemeStripColors : ProfessionalColorTable
    {
        private readonly ThemePalette p;
        internal ThemeStripColors(ThemePalette palette) { p = palette; UseSystemColors = false; }
        public override Color ToolStripGradientBegin => p.Panel;
        public override Color ToolStripGradientMiddle => p.Panel;
        public override Color ToolStripGradientEnd => p.Panel;
        public override Color ToolStripDropDownBackground => p.Panel;
        public override Color ToolStripBorder => p.Border;
        public override Color ImageMarginGradientBegin => p.Panel;
        public override Color ImageMarginGradientMiddle => p.Panel;
        public override Color ImageMarginGradientEnd => p.Panel;
        public override Color ImageMarginRevealedGradientBegin => p.Panel;
        public override Color ImageMarginRevealedGradientMiddle => p.Panel;
        public override Color ImageMarginRevealedGradientEnd => p.Panel;
        public override Color MenuBorder => p.Border;
        public override Color MenuItemBorder => p.Border;
        public override Color MenuItemSelected => p.Selection;
        public override Color MenuItemSelectedGradientBegin => p.Selection;
        public override Color MenuItemSelectedGradientEnd => p.Selection;
        public override Color MenuItemPressedGradientBegin => p.Button;
        public override Color MenuItemPressedGradientMiddle => p.Button;
        public override Color MenuItemPressedGradientEnd => p.Button;
        public override Color ButtonSelectedBorder => p.HighContrast ? p.SelectionText : p.Border;
        public override Color ButtonSelectedGradientBegin => p.Selection;
        public override Color ButtonSelectedGradientMiddle => p.Selection;
        public override Color ButtonSelectedGradientEnd => p.Selection;
        public override Color ButtonPressedBorder => p.HighContrast ? p.SelectionText : p.Border;
        public override Color ButtonPressedGradientBegin => p.Selection;
        public override Color ButtonPressedGradientMiddle => p.Selection;
        public override Color ButtonPressedGradientEnd => p.Selection;
        public override Color ButtonCheckedGradientBegin => p.Selection;
        public override Color ButtonCheckedGradientMiddle => p.Selection;
        public override Color ButtonCheckedGradientEnd => p.Selection;
        public override Color ButtonCheckedHighlight => p.Selection;
        public override Color ButtonCheckedHighlightBorder => p.HighContrast ? p.SelectionText : p.Border;
        public override Color CheckBackground => p.Selection;
        public override Color CheckSelectedBackground => p.Selection;
        public override Color CheckPressedBackground => p.Selection;
        public override Color SeparatorDark => p.Border;
        public override Color SeparatorLight => p.Panel;
        public override Color OverflowButtonGradientBegin => p.Button;
        public override Color OverflowButtonGradientMiddle => p.Button;
        public override Color OverflowButtonGradientEnd => p.Button;
        public override Color GripDark => p.Border;
        public override Color GripLight => p.Panel;
    }
}
