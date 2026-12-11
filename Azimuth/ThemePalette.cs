using System.Drawing;

namespace Azimuth
{
    // Only application chrome uses this palette. Galaxy drawing keeps its own colors.
    internal sealed class ThemePalette
    {
        internal static readonly Color LightAccent = Color.FromArgb(0, 120, 215);
        internal static readonly Color DarkAccent = Color.FromArgb(69, 139, 196);
        // Shared Light colors for custom control glyphs; null still means Light globally.
        internal static readonly ThemePalette LightChoices = new ThemePalette(false, true);
        internal readonly bool HighContrast;
        internal readonly Color Window, Panel, Input, Button, Border, ControlOutline, Text, Muted, Selection, SelectionText, SelectionGlyph;

        internal ThemePalette(bool highContrast) : this(highContrast, false) { }

        private ThemePalette(bool highContrast, bool lightChoices)
        {
            HighContrast = highContrast;
            if (lightChoices)
            {
                Window = SystemColors.Control;
                Panel = SystemColors.Control;
                Input = SystemColors.Window;
                Button = SystemColors.ControlLight;
                Border = Color.FromArgb(181, 181, 181);
                ControlOutline = Color.FromArgb(119, 119, 119);
                Text = SystemColors.ControlText;
                Muted = SystemColors.GrayText;
                Selection = LightAccent;
                SelectionText = Color.White;
                SelectionGlyph = Color.White;
                return;
            }
            Window = highContrast ? SystemColors.Control : Color.FromArgb(32, 32, 32);
            Panel = highContrast ? SystemColors.Control : Color.FromArgb(41, 41, 41);
            Input = highContrast ? SystemColors.Window : Color.FromArgb(48, 48, 48);
            Button = highContrast ? SystemColors.Control : Color.FromArgb(56, 56, 56);
            Border = highContrast ? SystemColors.WindowText : Color.FromArgb(80, 80, 80);
            ControlOutline = highContrast ? SystemColors.ControlText : Color.FromArgb(132, 132, 132);
            Text = highContrast ? SystemColors.ControlText : Color.FromArgb(238, 238, 238);
            Muted = highContrast ? SystemColors.GrayText : Color.FromArgb(184, 184, 184);
            Selection = highContrast ? SystemColors.Highlight : DarkAccent;
            // Small selected text needs more contrast than white provides on this blue.
            SelectionText = highContrast ? SystemColors.HighlightText : Color.FromArgb(16, 16, 16);
            SelectionGlyph = highContrast ? SystemColors.HighlightText : Color.White;
        }

        internal Color Foreground(Color original)
        {
            if (original == SystemColors.GrayText || original.ToArgb() == Color.DimGray.ToArgb()) return Muted;
            if (HighContrast) return Text;
            int rgb = original.ToArgb();
            // Keep the meaning of the existing colored actions and status labels.
            if (rgb == Color.DarkRed.ToArgb()) return Color.FromArgb(255, 153, 153);
            if (rgb == Color.DarkBlue.ToArgb()) return Color.FromArgb(155, 205, 255);
            if (rgb == Color.FromArgb(0, 106, 105).ToArgb()) return Color.FromArgb(123, 224, 211);
            if (rgb == Color.FromArgb(112, 48, 160).ToArgb()) return Color.FromArgb(220, 177, 255);
            if (rgb == Color.FromArgb(128, 85, 0).ToArgb()) return Color.FromArgb(255, 207, 128);
            return Text;
        }
    }
}
