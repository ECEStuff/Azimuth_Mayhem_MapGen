using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    internal static class ThemeTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
        private static bool Same(Color a, Color b) => a.ToArgb() == b.ToArgb();

        private static double LinearChannel(byte value)
        {
            double s = value / 255.0;
            return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        private static double Luminance(Color color) =>
            0.2126 * LinearChannel(color.R) + 0.7152 * LinearChannel(color.G) + 0.0722 * LinearChannel(color.B);

        private static double Contrast(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static void TestChoicePalette(ThemePalette dark)
        {
            Check(Same(dark.Selection, ThemePalette.DarkAccent), "Common Dark selection accent.");
            Check(Contrast(dark.SelectionText, dark.Selection) >= 4.5, "Selected text contrast.");
            Check(Contrast(dark.SelectionGlyph, dark.Selection) >= 3, "Selected glyph contrast.");
            var hc = new ThemePalette(true);
            Check(Same(hc.SelectionGlyph, SystemColors.HighlightText), "High Contrast glyph uses system color.");
            using (var image = new Bitmap(28, 28))
            using (var graphics = Graphics.FromImage(image))
            {
                foreach (int size in new[] { 13, 20, 26 })
                {
                    var r = new Rectangle(0, 0, size, size);
                    graphics.Clear(dark.Panel);
                    ThemeChoicePainter.DrawGlyph(graphics, r, dark, false, CheckState.Checked, true);
                    Check(Same(image.GetPixel(0, 0), dark.Selection), "Selected checkbox has no gray outline.");
                    graphics.Clear(dark.Panel);
                    ThemeChoicePainter.DrawGlyph(graphics, r, dark, true, CheckState.Checked, true);
                    Check(Same(image.GetPixel((size - 1) / 2, (size - 1) / 2), dark.SelectionGlyph), "Radio dot at center.");
                    graphics.Clear(dark.Panel);
                    ThemeChoicePainter.DrawGlyph(graphics, r, dark, false, CheckState.Indeterminate, true);
                    Check(Same(image.GetPixel((size - 1) / 2, (size - 1) / 2), dark.SelectionGlyph), "Indeterminate mark at center.");
                    graphics.Clear(dark.Panel);
                    ThemeChoicePainter.DrawGlyph(graphics, r, dark, false, CheckState.Checked, false);
                    Check(Same(image.GetPixel(0, 0), dark.ControlOutline), "Disabled checked state neutral.");
                }
            }
        }

        private static void TestChoiceThemeParity(ThemePalette dark)
        {
            var light = ThemePalette.LightChoices;
            var highContrast = new ThemePalette(true);
            Check(ReferenceEquals(ThemeChoicePainter.ResolvePalette(null, false), light), "Light choices use shared renderer from first run.");
            Check(ReferenceEquals(ThemeChoicePainter.ResolvePalette(dark, false), dark), "Dark choices use shared renderer.");
            Check(ThemeChoicePainter.ResolvePalette(highContrast, false) == null &&
                ThemeChoicePainter.ResolvePalette(null, true) == null &&
                ThemeChoicePainter.ResolvePalette(dark, true) == null, "High Contrast and Designer retain native choice rendering.");
            Check(Same(light.Selection, ThemePalette.LightAccent) && Same(light.SelectionGlyph, dark.SelectionGlyph), "Choice accent and glyph colors.");
            Check(Contrast(light.SelectionGlyph, light.Selection) >= 3, "Light selected glyph contrast.");
            using (var lightImage = new Bitmap(32, 32))
            using (var darkImage = new Bitmap(32, 32))
            using (var lg = Graphics.FromImage(lightImage))
            using (var dg = Graphics.FromImage(darkImage))
            {
                foreach (int size in new[] { 13, 16, 20, 26 })
                foreach (bool radio in new[] { false, true })
                foreach (CheckState checkState in new[] { CheckState.Checked, CheckState.Indeterminate })
                {
                    var bounds = new Rectangle(2, 2, size, size);
                    lg.Clear(Color.Black);
                    dg.Clear(Color.Black);
                    ThemeChoicePainter.DrawGlyph(lg, bounds, light, radio, checkState, true);
                    ThemeChoicePainter.DrawGlyph(dg, bounds, dark, radio, checkState, true);
                    int lightInk = 0, darkInk = 0;
                    for (int y = 0; y < 32; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        bool l = Same(lightImage.GetPixel(x, y), Color.White);
                        bool d = Same(darkImage.GetPixel(x, y), Color.White);
                        if (l) lightInk++;
                        if (d) darkInk++;
                        // Full-coverage pixels should match; antialias rounding may differ.
                        if (l != d)
                        {
                            Color other = l ? darkImage.GetPixel(x, y) : lightImage.GetPixel(x, y);
                            Check(other.R >= 250 && other.G >= 250 && other.B >= 250, "Choice mark geometry differs across themes.");
                        }
                    }
                    Check(lightInk > 0 && darkInk > 0, "Both themes draw a visible mark.");
                }
            }
            using (var form = new Form())
            using (var check = new ThemeCheckBox { Checked = true, Text = "Map option" })
            using (var radio = new ThemeRadioButton { Checked = true, Text = "Galaxy option" })
            {
                form.Controls.Add(check);
                form.Controls.Add(radio);
                var state = new ThemeFormState();
                Rectangle checkBounds = check.Bounds, radioBounds = radio.Bounds;
                if (!SystemInformation.HighContrast)
                    Check(check.ChoicePalette == light && radio.ChoicePalette == light, "Fresh Light controls share the palette.");
                state.Apply(form, dark);
                if (!SystemInformation.HighContrast)
                    Check(check.ChoicePalette == dark && radio.ChoicePalette == dark, "Dark controls share the palette.");
                state.Apply(form, highContrast);
                Check(check.ChoicePalette == null && radio.ChoicePalette == null, "High Contrast controls stay native.");
                state.Apply(form, null);
                Check(check.ActivePalette == null && radio.ActivePalette == null && check.Checked && radio.Checked &&
                    check.Bounds == checkBounds && radio.Bounds == radioBounds, "Light restoration retains state and dimensions.");
                if (!SystemInformation.HighContrast)
                    Check(check.ChoicePalette == light && radio.ChoicePalette == light, "Restored Light controls share the palette.");
            }
        }

        private static void TestMenuChecksAndProgress(ThemePalette dark)
        {
            using (var image = new Bitmap(100, 24))
            using (var graphics = Graphics.FromImage(image))
            {
                foreach (ThemePalette palette in new[] { null, dark })
                {
                    Color background = palette == null ? Color.White : palette.Panel;
                    Color mark = palette == null ? ThemePalette.LightAccent : palette.Selection;
                    graphics.Clear(background);
                    var glyph = new Rectangle(2, 2, 16, 16);
                    ThemeStripRenderer.DrawMenuCheck(graphics, glyph, mark);
                    Check(Same(image.GetPixel(2, 2), background) && Same(image.GetPixel(17, 17), background),
                        "Menu check has no filled square.");
                    bool ink = false;
                    for (int x = 2; x < 18; x++)
                        for (int y = 2; y < 18; y++)
                            ink |= !Same(image.GetPixel(x, y), background);
                    Check(ink, "Standalone menu check is visible.");
                    var bounds = new Rectangle(0, 0, 100, 24);
                    ThemeProgressBar.DrawFrame(graphics, bounds, palette, .5f);
                    Color track = palette == null ? Color.FromArgb(221, 221, 221) : palette.Input;
                    Color border = palette == null ? Color.FromArgb(181, 181, 181) : palette.Border;
                    Check(Same(image.GetPixel(0, 12), border), "Progress border uses palette.");
                    Check(Same(image.GetPixel(5, 12), track) && Same(image.GetPixel(50, 12), mark),
                        "Marquee track and segment use palette.");
                    ThemeProgressBar.DrawFrame(graphics, bounds, palette, .8f);
                    Check(Same(image.GetPixel(50, 12), track) && Same(image.GetPixel(85, 12), mark),
                        "Marquee moves without implying completion.");
                }
            }
            using (var form = new Form())
            using (var bar = new ThemeProgressBar())
            {
                form.Controls.Add(bar);
                var state = new ThemeFormState();
                Rectangle bounds = bar.Bounds;
                state.Apply(form, dark);
                Check(bar.ActivePalette == dark && bar.Bounds == bounds && !bar.TabStop, "Themed progress geometry.");
                state.Apply(form, new ThemePalette(true));
                Check(bar.UsesNativeRendering, "High Contrast uses native progress.");
                state.Apply(form, null);
                Check(bar.ActivePalette == null && bar.Bounds == bounds, "Light progress restored.");
            }
            using (var strip = new ToolStrip())
            using (var form = new Form())
            {
                var menu = new ToolStripDropDownButton("Appearance");
                var item = new ToolStripMenuItem("Dark") { Checked = true };
                menu.DropDownItems.Add(item);
                strip.Items.Add(menu);
                form.Controls.Add(strip);
                var light = new ActiveToolStripRenderer();
                strip.Renderer = light;
                menu.DropDown.Renderer = light;
                var state = new ThemeFormState();
                state.Apply(form, dark);
                Check(menu.DropDown.Renderer is ThemeStripRenderer && item.Checked, "Dark check renderer and state.");
                state.Apply(form, null);
                Check(ReferenceEquals(menu.DropDown.Renderer, light) && item.Checked, "Light check renderer restored.");
            }
        }

        private static void TestScrollBarScope()
        {
            using (var text = new TextBox { Multiline = true, ScrollBars = ScrollBars.Vertical })
            using (var single = new TextBox())
            using (var panel = new Panel { AutoScroll = true })
            using (var bar = new VScrollBar())
            using (var combo = new ComboBox())
            {
                Check(ThemeScrollBar.Supports(text) && ThemeScrollBar.Supports(panel) && ThemeScrollBar.Supports(bar), "Eligible scroll hosts.");
                Check(!ThemeScrollBar.Supports(single) && !ThemeScrollBar.Supports(combo), "Do not restyle single-line text or combo windows.");
                using (var theme = new ThemeScrollBar(bar))
                {
                    Check(!bar.IsHandleCreated, "Do not create handles during theme preparation.");
                    bar.CreateControl();
                    bar.Value = 12;
                    theme.Dispose();
                    Check(bar.Value == 12, "Theme restoration preserves scroll value.");
                }
            }
        }

        private static void TestGateIndicators(ThemePalette dark)
        {
            using (var form = new Form())
            using (var gate = new ThemeGateButton { Name = "btnGateEast", Size = new Size(30, 10), Tag = "East" })
            using (var marker = new ThemeSectorMarker())
            {
                form.Controls.Add(gate);
                form.Controls.Add(marker);
                var state = new ThemeFormState();
                Rectangle gateBounds = gate.Bounds, markerBounds = marker.Bounds;
                Check(!marker.TabStop && !marker.CanSelect, "Sector marker is not interactive.");
                Check(!gate.GateExists && Same(gate.BackColor, Color.FromArgb(181, 181, 181)), "Light absent gate.");
                gate.GateExists = true;
                Check(Same(gate.BackColor, Color.FromArgb(0, 120, 215)), "Light connected gate.");
                state.PrepareForShow(form, dark);
                state.ApplyOnLoad(form, dark);
                Check(gate.GateExists && Same(gate.BackColor, Color.FromArgb(69, 139, 196)), "Dark connected gate.");
                gate.GateExists = false;
                Check(Same(gate.BackColor, Color.FromArgb(85, 85, 85)), "Dark absent gate.");
                state.Apply(form, new ThemePalette(true));
                Check(!gate.GateExists && Same(gate.BackColor, SystemColors.Control), "High Contrast absent gate.");
                gate.GateExists = true;
                Check(Same(gate.BackColor, SystemColors.Highlight), "High Contrast connected gate.");
                state.Apply(form, null);
                Check(gate.GateExists && Same(gate.BackColor, Color.FromArgb(0, 120, 215)), "Restore Light with current gate state.");
                Check(gate.Bounds == gateBounds && marker.Bounds == markerBounds && (string)gate.Tag == "East" && gate.FlatStyle == FlatStyle.Flat,
                    "Gate geometry, identity and flat style survive theme changes.");
                using (var bitmap = new Bitmap(14, 14))
                using (var graphics = Graphics.FromImage(bitmap))
                {
                    foreach (ThemePalette palette in new[] { null, dark, new ThemePalette(true) })
                    {
                        ThemeSectorMarker.DrawMarker(graphics, new Rectangle(0, 0, 14, 14), palette);
                        Color expected = palette == null ? Color.FromArgb(128, 128, 128) : palette.HighContrast ? SystemColors.WindowText : Color.FromArgb(153, 153, 153);
                        Check(Same(bitmap.GetPixel(0, 7), expected), "Sector marker outline follows palette.");
                    }
                }
            }
        }

        private static void TestNumericOuterBorder(ThemePalette dark)
        {
            var bounds = new Rectangle(0, 0, 64, 22);
            using (var bitmap = new Bitmap(bounds.Width, bounds.Height))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                foreach (ThemePalette palette in new[] { dark, null, new ThemePalette(true) })
                foreach (BorderStyle border in new[] { BorderStyle.Fixed3D, BorderStyle.FixedSingle, BorderStyle.None })
                {
                    graphics.Clear(dark.Input);
                    graphics.DrawRectangle(Pens.White, 0, 0, bounds.Width - 1, bounds.Height - 1);
                    ThemeNumericUpDown.DrawOuterBorder(graphics, bounds, palette, border);
                    Color expected = palette == dark && border != BorderStyle.None ? dark.Border : Color.White;
                    Check(Same(bitmap.GetPixel(32, 0), expected) && Same(bitmap.GetPixel(32, 21), expected) &&
                        Same(bitmap.GetPixel(0, 11), expected) && Same(bitmap.GetPixel(63, 11), expected),
                        "Numeric outer frame follows Dark only when a border is configured.");
                    Check(Same(bitmap.GetPixel(32, 11), dark.Input) && Same(bitmap.GetPixel(1, 1), dark.Input),
                        "Numeric outline does not overwrite the edit area.");
                }
            }
        }

        private static void TestFolderPathLabel(ThemePalette dark)
        {
            using (var form = new Form())
            using (var label = new Label { BackColor = Color.Transparent, AutoEllipsis = true })
            {
                form.Controls.Add(label);
                var state = new ThemeFormState();
                Rectangle bounds = label.Bounds;
                foreach (string path in new[] { string.Empty, @"D:\Custom Music" })
                {
                    label.Text = path;
                    foreach (ThemePalette palette in new[] { dark, new ThemePalette(true), null })
                    {
                        state.Apply(form, palette);
                        Check(label.BackColor == Color.Transparent, "Folder path label blends with its parent in every theme.");
                        Check(label.Text == path && label.Bounds == bounds && label.AutoEllipsis,
                            "Theme changes preserve folder text and geometry.");
                    }
                }
            }
        }

        private static void TestComboSelectionPolicy(ThemePalette dark)
        {
            var closed = DrawItemState.Selected | DrawItemState.ComboBoxEdit | DrawItemState.Focus;
            Check(!ThemeComboBox.ShowSelectionAccent(closed, true, false), "Normal closed selection is neutral even when focused.");
            Check(ThemeComboBox.ShowSelectionAccent(DrawItemState.Selected, true, false), "Popup selection is highlighted.");
            Check(!ThemeComboBox.ShowSelectionAccent(DrawItemState.Selected, true, true), "Disabled selection is neutral.");
            Check(ThemeComboBox.ShowSelectionAccent(closed, false, false), "Native/High Contrast selection is preserved.");
            using (var combo = new ThemeComboBox { DropDownStyle = ComboBoxStyle.DropDownList })
            using (var hosted = new ThemeToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList })
            using (var bitmap = new Bitmap(140, 24))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var bounds = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
                foreach (var c in new ComboBox[] { combo, hosted.ComboBox })
                {
                    c.Items.AddRange(new object[] { "First", "Second" });
                    c.SelectedIndex = 1;
                    foreach (var p in new[] { null, dark, new ThemePalette(true) })
                    {
                        if (SystemInformation.HighContrast && (p == null || !p.HighContrast)) continue;
                        bool hc = p != null && p.HighContrast;
                        Color selected = hc || p == null ? SystemColors.Highlight : p.Selection;
                        Color selectedText = hc || p == null ? SystemColors.HighlightText : p.SelectionText;
                        Color neutral = p == null ? c.BackColor : p.Input;
                        var e = new DrawItemEventArgs(graphics, c.Font, bounds, 1, closed, selectedText, selected);
                        ThemeComboBox.DrawChoiceItem(c, e, p);
                        Check(Same(bitmap.GetPixel(100, 12), hc ? selected : neutral), "Closed selection has expected background.");
                        ThemeComboBox.DrawChoiceItem(c, new DrawItemEventArgs(graphics, c.Font, bounds, 1,
                            DrawItemState.Selected, selectedText, selected), p);
                        Check(Same(bitmap.GetPixel(100, 12), selected), "Popup selection keeps its highlight.");
                        Check(c.SelectedIndex == 1, "Drawing does not change selected value.");
                    }
                }
            }
        }

        private static void TestFlatTabHeaders(ThemePalette dark)
        {
            foreach (var palette in new[] { ThemePalette.LightChoices, dark, new ThemePalette(true) })
            foreach (int dpi in new[] { 96, 144, 192 })
            {
                var bounds = new Rectangle(4, 4, 100 * dpi / 96, 24 * dpi / 96);
                using (var bitmap = new Bitmap(bounds.Right + 4, bounds.Bottom + 4))
                {
                    bitmap.SetResolution(dpi, dpi);
                    using (var graphics = Graphics.FromImage(bitmap))
                    foreach (bool selected in new[] { false, true })
                    {
                        graphics.Clear(Color.Magenta);
                        ThemeManager.DrawFlatTabHeader(graphics, bounds, SystemFonts.DefaultFont, "", palette, selected, true, false);
                        Check(Same(bitmap.GetPixel(bounds.Left + bounds.Width / 2, bounds.Top + 2),
                            selected && palette.HighContrast ? palette.Selection : palette.Panel), "Tab surface follows theme selection policy.");
                        Check(Same(bitmap.GetPixel(bounds.Left + bounds.Width / 2, bounds.Bottom - 2),
                            selected ? palette.Selection : palette.Panel), "Only selected header has accent or system highlight.");
                        Check(Same(bitmap.GetPixel(bounds.Left - 1, bounds.Top), Color.Magenta) &&
                            Same(bitmap.GetPixel(bounds.Right, bounds.Top), Color.Magenta) &&
                            Same(bitmap.GetPixel(bounds.Left, bounds.Top - 1), Color.Magenta) &&
                            Same(bitmap.GetPixel(bounds.Left, bounds.Bottom), Color.Magenta), "Header paint never bulges outside its bounds.");
                    }
                }
            }
            using (var tabs = new ThemeTabControl { DrawMode = TabDrawMode.OwnerDrawFixed, Size = new Size(360, 120) })
            {
                tabs.TabPages.Add("Mayhem (9972)");
                tabs.TabPages.Add("Extensions (9973)");
                var handle = tabs.Handle;
                var first = tabs.GetTabRect(0);
                var second = tabs.GetTabRect(1);
                tabs.SelectedIndex = 1;
                Check(tabs.Handle == handle, "Changing tabs preserves native handle.");
                Check(tabs.GetTabRect(0) == first && tabs.GetTabRect(1) == second,
                    "Native tab rectangles remain stable across selection.");
            }
        }

        private static void TestBufferedComboFace(ThemePalette dark)
        {
            Check(ThemeControlBorder.UsesBufferedComboFace(ComboBoxStyle.DropDownList, dark),
                "Dark non-editable dropdown owns its collapsed paint.");
            Check(ThemeControlBorder.UsesBufferedComboFace(ComboBoxStyle.DropDownList, ThemePalette.LightChoices),
                "Light non-editable dropdown composes its native face and shared arrow off-screen.");
            foreach (var palette in new[] { null, new ThemePalette(true) })
                Check(!ThemeControlBorder.UsesBufferedComboFace(ComboBoxStyle.DropDownList, palette),
                    "Native-only and High Contrast keep their existing paint paths.");
            foreach (var palette in new[] { dark, ThemePalette.LightChoices })
                Check(!ThemeControlBorder.UsesBufferedComboFace(ComboBoxStyle.DropDown, palette) &&
                    !ThemeControlBorder.UsesBufferedComboFace(ComboBoxStyle.Simple, palette),
                    "Editable combos retain native client paint in both themes.");
            foreach (int dpi in new[] { 96, 144, 192 })
            foreach (bool rtl in new[] { false, true })
            foreach (bool enabled in new[] { false, true })
            foreach (bool pressed in new[] { false, true })
            {
                int w = 120 * dpi / 96, h = 24 * dpi / 96, bw = 17 * dpi / 96;
                var bounds = new Rectangle(0, 0, w, h);
                var button = new Rectangle(rtl ? 1 : w - bw - 1, 1, bw, h - 2);
                using (var bitmap = new Bitmap(w, h))
                {
                    bitmap.SetResolution(dpi, dpi);
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.Magenta);
                        ThemeControlBorder.DrawCollapsedCombo(graphics, bounds, button, Rectangle.Empty,
                            dark, SystemFonts.DefaultFont, "", enabled, pressed, rtl, enabled);
                    }
                    Check(Same(bitmap.GetPixel(0, 0), dark.Border) && Same(bitmap.GetPixel(w - 1, h - 1), dark.Border),
                        "Entire collapsed frame has dark border.");
                    Check(Same(bitmap.GetPixel(w / 2, h / 2), dark.Input), "Neutral dark text surface.");
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        Check(!Same(bitmap.GetPixel(x, y), Color.Magenta), "No unpainted client pixels.");
                }
            }
        }

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendComboTestMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

        // Exercise actual HWNDs, rather than testing only the independent arrow painter.
        private static void TestLightComboPrint()
        {
            if (SystemInformation.HighContrast) return;
            using (var form = new Form { Width = 360, Height = 180, ShowInTaskbar = false })
            using (var standalone = new ThemeComboBox { Left = 12, Top = 50, Width = 180,
                DropDownStyle = ComboBoxStyle.DropDownList })
            using (var strip = new ToolStrip())
            using (var hosted = new ThemeToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 })
            {
                strip.Items.Add(hosted);
                form.Controls.Add(standalone);
                form.Controls.Add(strip);
                foreach (var combo in new ComboBox[] { standalone, hosted.ComboBox })
                {
                    combo.Items.AddRange(new object[] { "First option", "Second option" });
                    combo.SelectedIndex = 1;
                }
                form.Show();
                Application.DoEvents();
                foreach (var combo in new ComboBox[] { standalone, hosted.ComboBox })
                {
                    foreach (bool enabled in new[] { true, false })
                    {
                        combo.Enabled = enabled;
                        int w = combo.ClientSize.Width, h = combo.ClientSize.Height;
                        Check(w > 0 && h > 0, "Light test combo has a visible client area.");
                        Rectangle button;
                        bool pressed;
                        Check(ThemeControlBorder.TryGetComboButton(combo.Handle, out button, out pressed),
                            "Native combo button geometry available.");
                        using (var bitmap = CaptureComboClient(combo))
                        {
                            int ink = 0;
                            Color glyph = ThemeArrowPainter.GlyphColor(ThemePalette.LightChoices, enabled, enabled && pressed);
                            var glyphArea = Rectangle.Intersect(Rectangle.Inflate(new Rectangle(0, 0, w, h), -1, -1), button);
                            for (int y = 0; y < h; y++)
                            for (int x = 0; x < w; x++)
                            {
                                Color pixel = bitmap.GetPixel(x, y);
                                Check(!Same(pixel, Color.Magenta), "Light print path covers the complete client area.");
                                if (glyphArea.Contains(x, y) && Same(pixel, glyph)) ink++;
                            }
                            Check(ink > 0, "Shared Light chevron survives the real HWND print path.");
                            if (enabled)
                            {
                                // Ensure native printing has not silently omitted the selected text.
                                // Compare only the text interior, not the focus frame or arrow.
                                combo.SelectedIndex = 0;
                                using (var first = CaptureComboClient(combo))
                                {
                                    int changed = 0;
                                    for (int y = 3; y < h - 3; y++)
                                    for (int x = 4; x < Math.Min(w - 4, button.Left - 2); x++)
                                        if (!Same(bitmap.GetPixel(x, y), first.GetPixel(x, y))) changed++;
                                    Check(changed > 0, "Native Light print reflects the selected text.");
                                }
                                combo.SelectedIndex = 1;
                            }
                        }
                        Check(combo.SelectedIndex == 1 && combo.Items.Count == 2,
                            "Light paint preserves selection and items.");
                    }
                    combo.Enabled = true;
                }
            }
        }

        private static Bitmap CaptureComboClient(ComboBox combo)
        {
            var bitmap = new Bitmap(combo.ClientSize.Width, combo.ClientSize.Height,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);
            try
            {
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.Magenta);
                    IntPtr dc = g.GetHdc();
                    try { SendComboTestMessage(combo.Handle, 0x0318, dc, new IntPtr(0x000C)); }
                    finally { g.ReleaseHdc(dc); }
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        private static void TestComboSeparator(ThemePalette dark)
        {
            var bounds = new Rectangle(0, 0, 100, 22);
            foreach (int dpi in new[] { 96, 144, 192 })
            {
                int seam = dpi / 48;
                foreach (bool rtl in new[] { false, true })
                {
                    // Model a standalone DropDownList where the native item and button touch.
                    var nativeButton = new Rectangle(rtl ? 1 : 82, 1, 17, 20);
                    var paintButton = ThemeControlBorder.GetComboButtonPaintBounds(nativeButton, dpi, rtl);
                    Check(paintButton.Width == nativeButton.Width + seam, "DPI-scaled divider coverage.");
                    Check(rtl ? paintButton.Left == nativeButton.Left : paintButton.Right == nativeButton.Right,
                        "Only the text-facing edge expands.");
                    using (var bitmap = new Bitmap(bounds.Width, bounds.Height))
                    {
                        bitmap.SetResolution(dpi, dpi);
                        using (var graphics = Graphics.FromImage(bitmap))
                        {
                            graphics.Clear(dark.Input);
                            int first = rtl ? nativeButton.Right : nativeButton.Left - seam;
                            // Seed the previously exposed native white pixels.
                            graphics.FillRectangle(Brushes.White, first, 1, seam, 20);
                            ThemeControlBorder.DrawComboButton(graphics, bounds, paintButton, dark, true, false, rtl);
                            ThemeControlBorder.DrawComboOutline(graphics, bounds, dark.Border);
                            int divider = rtl ? paintButton.Right - 1 : paintButton.Left;
                            Check(Same(bitmap.GetPixel(divider, 3), dark.Border), "Gray standalone combo divider.");
                            for (int x = first; x < first + seam; x++)
                                Check(!Same(bitmap.GetPixel(x, 3), Color.White), "No exposed native white separator.");
                            Check(Same(bitmap.GetPixel(rtl ? first + seam : first - 1, 3), dark.Input),
                                "Selected item interior remains intact.");
                            Check(Same(bitmap.GetPixel(0, 0), dark.Border), "Outer border preserved.");
                        }
                    }
                }
            }
        }

        private static int CheckArrowMask(Bitmap lightImage, Bitmap darkImage, Rectangle bounds,
            Color lightInk, Color darkInk, string message)
        {
            int count = 0;
            for (int y = bounds.Top; y < bounds.Bottom; y++)
            for (int x = bounds.Left; x < bounds.Right; x++)
            {
                bool l = Same(lightImage.GetPixel(x, y), lightInk);
                bool d = Same(darkImage.GetPixel(x, y), darkInk);
                Check(l == d, message);
                if (l) count++;
            }
            Check(count > 0, "Arrow glyph is visible.");
            return count;
        }

        private static void TestArrowThemeParity(ThemePalette dark)
        {
            var light = ThemePalette.LightChoices;
            Check(ThemeArrowPainter.ResolvePalette(null, false) == light &&
                ThemeArrowPainter.ResolvePalette(dark, false) == dark, "Both normal themes resolve to the shared arrow renderer.");
            Check(ThemeArrowPainter.ResolvePalette(new ThemePalette(true), false) == null &&
                ThemeArrowPainter.ResolvePalette(dark, true) == null &&
                ThemeArrowPainter.ResolvePalette(null, true) == null, "High Contrast and Designer retain native arrows.");
            foreach (int dpi in new[] { 96, 144, 192 })
            {
                int w = 16 * dpi / 96, h = 20 * dpi / 96;
                var spinner = new Rectangle(2, 2, w, h);
                var nativeCombo = new Rectangle(82 * dpi / 96, 1, w, h);
                var combo = new Rectangle(0, 0, 100 * dpi / 96, h + 2);
                using (var li = new Bitmap(combo.Width, h + 4))
                using (var di = new Bitmap(combo.Width, h + 4))
                {
                    li.SetResolution(dpi, dpi);
                    di.SetResolution(dpi, dpi);
                    using (var lg = Graphics.FromImage(li))
                    using (var dg = Graphics.FromImage(di))
                    {
                        foreach (bool enabled in new[] { true, false })
                        foreach (bool pressed in new[] { false, true })
                        {
                            if (!enabled && pressed) continue;
                            Color lc = ThemeArrowPainter.GlyphColor(light, enabled, pressed);
                            Color dc = ThemeArrowPainter.GlyphColor(dark, enabled, pressed);
                            foreach (bool rtl in new[] { false, true })
                            {
                                var button = rtl ? new Rectangle(1, 1, w, h) : nativeCombo;
                                lg.Clear(Color.Magenta); dg.Clear(Color.Magenta);
                                ThemeControlBorder.DrawComboButton(lg, combo, button, light, enabled, pressed, rtl, button);
                                ThemeControlBorder.DrawComboButton(dg, combo,
                                    ThemeControlBorder.GetComboButtonPaintBounds(button, dpi, rtl), dark, enabled, pressed, rtl, button);
                                // Compare the native button interior; the Dark-only separator is outside it.
                                var interior = Rectangle.Inflate(button, -1, -1);
                                CheckArrowMask(li, di, interior, lc, dc, "Dropdown chevron geometry differs across themes.");
                                Check(Same(li.GetPixel(combo.Width / 2, h / 2), Color.Magenta) &&
                                    Same(di.GetPixel(combo.Width / 2, h / 2), Color.Magenta), "Dropdown arrow does not paint the text area.");
                            }
                            lg.Clear(Color.Magenta); dg.Clear(Color.Magenta);
                            Point mouse = pressed ? new Point(spinner.Left + w / 2, spinner.Top + 2) : new Point(-1, -1);
                            ThemeNumericUpDown.DrawSpinner(lg, spinner, light, enabled, mouse, pressed);
                            ThemeNumericUpDown.DrawSpinner(dg, spinner, dark, enabled, mouse, pressed);
                            var up = new Rectangle(spinner.Left + 1, spinner.Top + 1, w - 2, h / 2 - 2);
                            var down = new Rectangle(spinner.Left + 1, spinner.Top + h / 2 + 1, w - 2, h / 2 - 2);
                            int upInk = CheckArrowMask(li, di, up, lc, dc, "Up-arrow geometry differs across themes.");
                            int downInk = CheckArrowMask(li, di, down,
                                ThemeArrowPainter.GlyphColor(light, enabled, false), ThemeArrowPainter.GlyphColor(dark, enabled, false),
                                "Down-arrow geometry differs across themes.");
                            Check(upInk == downInk, "Up/down arrow glyphs have equal area.");
                        }
                        // Compare glyphs inside their actual ink bounds, independent of centering.
                        lg.Clear(Color.Magenta); dg.Clear(Color.Magenta);
                        ThemeArrowPainter.DrawSpinArrow(lg, spinner, Color.Black, true);
                        ThemeArrowPainter.DrawSpinArrow(dg, spinner, Color.Black, false);
                        int first = spinner.Bottom, last = spinner.Top - 1;
                        for (int y = spinner.Top; y < spinner.Bottom; y++)
                        for (int x = spinner.Left; x < spinner.Right; x++)
                            if (Same(li.GetPixel(x, y), Color.Black)) { first = Math.Min(first, y); last = Math.Max(last, y); }
                        Check(first < last, "Numeric glyph contains multiple rows.");
                        for (int y = first; y <= last; y++)
                        for (int x = spinner.Left; x < spinner.Right; x++)
                            Check(Same(li.GetPixel(x, y), di.GetPixel(x, first + last - y)), "Numeric arrows are mirrored.");
                    }
                }
            }
        }

        private static void TestOverflow(ThemePalette dark)
        {
            using (var form = new Form { ClientSize = new Size(360, 160), ShowInTaskbar = false })
            using (var strip = new ThemeToolStrip { GripStyle = ToolStripGripStyle.Hidden })
            {
                var first = new ToolStripButton("Reset selected") { Overflow = ToolStripItemOverflow.Always };
                var second = new ToolStripDropDownButton("Reference defaults") { Overflow = ToolStripItemOverflow.Always };
                second.DropDownItems.Add("Choose reference");
                var third = new ToolStripButton("Reset page to defaults") { Overflow = ToolStripItemOverflow.Always };
                var right = new ToolStripButton("Cancel") { Alignment = ToolStripItemAlignment.Right, Overflow = ToolStripItemOverflow.Never };
                strip.Items.AddRange(new ToolStripItem[] { first, second, third, right });
                form.Controls.Add(strip);
                var popup = (ThemeStripOverflow)strip.OverflowButton.DropDown;
                var originalRenderer = popup.RenderMode;
                Color originalBack = popup.BackColor;
                var state = new ThemeFormState();
                form.Show();
                try
                {
                    foreach (ThemePalette palette in new[] { null, dark, new ThemePalette(true), null })
                    {
                        state.Apply(form, palette);
                        strip.PerformLayout();
                        Check(popup.DisplayedItemCount == 3, "Overflow must contain three unique commands, including with right-aligned items.");
                        Check(strip.Items.Count == 4 && first.Owner == strip && second.Owner == strip && third.Owner == strip,
                            "Overflow correction must not remove or reparent owned items.");
                        Check(right.Placement == ToolStripItemPlacement.Main, "Right-aligned action stays on toolbar.");
                        strip.OverflowButton.ShowDropDown();
                        Application.DoEvents();
                        Check(popup.Visible, "Overflow opens.");
                        int top = Math.Min(first.Bounds.Top, Math.Min(second.Bounds.Top, third.Bounds.Top));
                        Check(top <= popup.Padding.Top + Math.Max(first.Margin.Top, Math.Max(second.Margin.Top, third.Margin.Top)) + 2,
                            "Overflow has no phantom rows at the top.");
                        Check(popup.ClientRectangle.Contains(first.Bounds) && popup.ClientRectangle.Contains(second.Bounds) && popup.ClientRectangle.Contains(third.Bounds),
                            "All overflow commands fit inside the popup.");
                        if (palette != null)
                        {
                            Check(popup.Renderer is ThemeStripRenderer && Same(popup.BackColor, palette.Panel), "Overflow uses active palette.");
                            Check(Same(first.ForeColor, palette.Text), "Overflow command text follows active palette.");
                            using (var bitmap = new Bitmap(first.Width, first.Height))
                            using (var graphics = Graphics.FromImage(bitmap))
                            {
                                first.Checked = true;
                                graphics.Clear(Color.Magenta);
                                popup.Renderer.DrawButtonBackground(new ToolStripItemRenderEventArgs(graphics, first));
                                Check(Same(bitmap.GetPixel(first.Width / 2, first.Height / 2), palette.Selection),
                                    "Checked overflow command has themed background.");
                                first.Checked = false;
                                first.Enabled = false;
                                graphics.Clear(Color.Magenta);
                                popup.Renderer.DrawButtonBackground(new ToolStripItemRenderEventArgs(graphics, first));
                                Check(Same(bitmap.GetPixel(first.Width / 2, first.Height / 2), palette.Panel),
                                    "Disabled overflow command has themed background.");
                                first.Enabled = true;
                            }
                        }
                        else
                        {
                            Check(popup.RenderMode == originalRenderer && Same(popup.BackColor, originalBack), "Light overflow appearance restored.");
                        }
                        popup.Close();
                    }
                    // Move commands back to the toolbar and force another narrow layout.
                    first.Overflow = second.Overflow = third.Overflow = ToolStripItemOverflow.AsNeeded;
                    form.ClientSize = new Size(900, 160);
                    strip.PerformLayout();
                    Check(popup.DisplayedItemCount == 0, "Wide toolbar has no stale overflow commands.");
                    form.ClientSize = new Size(180, 160);
                    strip.PerformLayout();
                    int expected = 0;
                    foreach (ToolStripItem item in strip.Items)
                        if (item.Placement == ToolStripItemPlacement.Overflow) expected++;
                    Check(expected > 0 && popup.DisplayedItemCount == expected, "Resize rebuilds unique overflow entries.");
                    int clicks = 0;
                    first.Click += (s, e) => clicks++;
                    first.PerformClick();
                    Check(clicks == 1, "Original action fires exactly once.");
                }
                finally { form.Close(); }
            }
        }

        private static void TestOpaqueToolbarBackground(ThemePalette dark)
        {
            using (var strip = new ThemeToolStrip { AutoSize = false, Size = new Size(160, 25) })
            using (var bitmap = new Bitmap(160, 25))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var renderer = new ThemeStripRenderer(dark);
                strip.Renderer = renderer;
                Check(renderer.UsesOpaqueToolbarBackground, "Dark toolbar owns its opaque background.");
                Check(!new ThemeStripRenderer(new ThemePalette(true)).UsesOpaqueToolbarBackground,
                    "High Contrast retains its normal background path.");
                // Simulate a dirty paint buffer, including the unused toolbar area.
                graphics.Clear(Color.Magenta);
                renderer.DrawToolStripBackground(new ToolStripRenderEventArgs(graphics, strip,
                    strip.ClientRectangle, strip.BackColor));
                for (int y = 0; y < bitmap.Height; y++)
                    for (int x = 0; x < bitmap.Width; x++)
                        Check(Same(bitmap.GetPixel(x, y), dark.Panel), "Dark toolbar background must be opaque throughout.");

                // Also exercise the actual control's background override on a partial repaint.
                graphics.Clear(Color.Magenta);
                var clip = new Rectangle(20, 4, 60, 14);
                graphics.SetClip(clip);
                var paint = typeof(ThemeToolStrip).GetMethod("OnPaintBackground",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                using (var args = new PaintEventArgs(graphics, clip))
                    paint.Invoke(strip, new object[] { args });
                graphics.ResetClip();
                for (int y = 0; y < bitmap.Height; y++)
                    for (int x = 0; x < bitmap.Width; x++)
                        Check(Same(bitmap.GetPixel(x, y), clip.Contains(x, y) ? dark.Panel : Color.Magenta),
                            "Partial toolbar repaint must cover the dirty region and respect clipping.");
            }
        }

        private static void TestPreparedDialog(ThemePalette dark)
        {
            using (var form = new Form { ShowInTaskbar = false })
            using (var button = new Button { BackColor = Color.Linen, UseVisualStyleBackColor = false })
            using (var gate = new Button { Name = "btnGateEast", BackColor = Color.Maroon, UseVisualStyleBackColor = false })
            using (var strip = new ThemeToolStrip { Dock = DockStyle.Top })
            {
                form.Controls.Add(button);
                form.Controls.Add(gate);
                form.Controls.Add(strip);
                var state = new ThemeFormState();
                Color originalWindow = form.BackColor;
                ToolStripRenderMode originalStripMode = strip.RenderMode;
                state.PrepareForShow(form, dark);
                Check(!form.Visible && Same(form.BackColor, dark.Window) && Same(button.BackColor, dark.Button),
                    "Prepared dialog uses Dark before becoming visible.");
                var preparedRenderer = strip.Renderer;
                Check(preparedRenderer is ThemeStripRenderer && Same(strip.BackColor, dark.Panel),
                    "Prepared toolbar is themed before its owner is visible.");
                int windowChanges = 0, buttonChanges = 0;
                form.BackColorChanged += (s, e) => windowChanges++;
                button.BackColorChanged += (s, e) => buttonChanges++;
                form.Load += (s, e) => state.ApplyOnLoad(form, dark);
                form.Show();
                try
                {
                    Check(windowChanges == 0 && buttonChanges == 0, "Load must not restore and reapply a prepared palette.");
                    Check(Same(form.BackColor, dark.Window) && Same(gate.BackColor, Color.Maroon), "Prepared theme and gate colors survive Load.");
                    Check(ReferenceEquals(strip.Renderer, preparedRenderer), "Load must retain the prepared toolbar renderer.");
                    state.Apply(form, null);
                    Check(strip.RenderMode == originalStripMode, "Prepared toolbar restores its original Light renderer mode.");
                    Check(Same(form.BackColor, originalWindow) && Same(button.BackColor, Color.Linen), "Prepared dialog restores original Light appearance.");
                }
                finally { form.Hide(); }

                state.PrepareForShow(form, dark);
                var highContrast = new ThemePalette(true);
                state.ApplyOnLoad(form, highContrast);
                Check(Same(form.BackColor, highContrast.Window), "A changed palette must still be applied at Load.");
                state.Apply(form, null);
                state.ApplyOnLoad(form, dark);
                Check(Same(form.BackColor, dark.Window), "Unprepared forms retain normal Load-time styling.");
                state.Apply(form, null);
            }
        }

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Check(ThemeManager.ParseMode(null) == AppearanceMode.Light, "Missing preference must retain Light.");
            Check(ThemeManager.ParseMode("invalid") == AppearanceMode.Light, "Invalid preference must retain Light.");
            Check(ThemeManager.ParseMode("dark") == AppearanceMode.Dark, "Dark preference.");
            Check(ThemeManager.ParseMode("System") == AppearanceMode.System, "System preference.");
            foreach (AppearanceMode mode in Enum.GetValues(typeof(AppearanceMode)))
            foreach (bool windowsDark in new[] { false, true })
            {
                int expected = mode == AppearanceMode.Dark || (mode == AppearanceMode.System && windowsDark) ? 1 : 0;
                Check(ThemeManager.Resolve(mode, windowsDark, false) == expected, "Theme resolution.");
                Check(ThemeManager.Resolve(mode, windowsDark, true) == 2, "High Contrast must take priority.");
            }
            string dir = Path.Combine(Path.GetTempPath(), "AzimuthThemeTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path = Path.Combine(dir, "Settings.txt");
                File.WriteAllLines(path, new[] { "UiLanguage|07", "ConfigReference.example|<reference />" });
                var settings = new ApplicationSettings(path);
                settings.Set("Theme", AppearanceMode.Dark.ToString());
                Check(new ApplicationSettings(path).Get("Theme") == "Dark", "Theme persistence.");
                Check(settings.Get("UiLanguage") == "07", "UI language preserved.");
                Check(settings.Get("ConfigReference.example") == "<reference />", "Reference preserved.");
            }
            finally { Directory.Delete(dir, true); }

            var dark = new ThemePalette(false);
            TestChoicePalette(dark);
            TestChoiceThemeParity(dark);
            TestMenuChecksAndProgress(dark);
            TestScrollBarScope();
            TestGateIndicators(dark);
            TestNumericOuterBorder(dark);
            TestFolderPathLabel(dark);
            TestComboSelectionPolicy(dark);
            TestFlatTabHeaders(dark);
            TestBufferedComboFace(dark);
            TestLightComboPrint();
            TestComboSeparator(dark);
            TestArrowThemeParity(dark);
            TestOverflow(dark);
            TestOpaqueToolbarBackground(dark);
            TestPreparedDialog(dark);
            using (var form = new Form())
            using (var map = new PictureBox { BackColor = Color.FromArgb(64, 64, 64) })
            using (var gate = new Button { Name = "btnGateEast", BackColor = Color.Maroon, UseVisualStyleBackColor = false })
            using (var button = new Button { BackColor = Color.Linen, UseVisualStyleBackColor = false })
            using (var warning = new Label { ForeColor = Color.DarkRed })
            using (var tabs = new ThemeTabControl { DrawMode = TabDrawMode.OwnerDrawFixed })
            using (var combo = new ThemeComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false })
            using (var group = new ThemeGroupBox { Text = "Music" })
            using (var check = new ThemeCheckBox { Checked = true })
            using (var radio = new ThemeRadioButton { Checked = true })
            using (var slider = new ThemeTrackBar { Minimum = 3, Maximum = 10, Value = 7, TickStyle = TickStyle.None })
            using (var spinner = new ThemeNumericUpDown { Minimum = -5, Maximum = 5, Value = -2 })
            using (var grid = new ConfigSettingsGrid { SelectionMode = DataGridViewSelectionMode.FullRowSelect })
            using (var strip = new ToolStrip())
            using (var link = new LinkLabel())
            using (var help = new RichTextBox { Text = "Help text", ReadOnly = true })
            {
                combo.Items.Add("Argon");
                combo.SelectedIndex = 0;
                FlatStyle originalFlat = combo.FlatStyle;
                var menu = new ToolStripDropDownButton("Appearance");
                menu.DropDownItems.Add(new ToolStripMenuItem("Dark"));
                strip.Items.Add(menu);
                var sections = new ThemeToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                sections.Items.AddRange(new object[] { "All sections", "Combat" });
                sections.SelectedIndex = 1;
                strip.Items.Add(sections);
                var item = new ToolStripButton("Show map") { Checked = true };
                strip.Items.Add(item);
                tabs.Size = new Size(400, 160);
                var page = new TabPage("Mayhem");
                tabs.TabPages.Add(page);
                page.Controls.Add(grid);
                grid.Columns.Add("Value", "Value");
                grid.Rows.Add("20");
                form.Controls.AddRange(new Control[] { map, gate, button, warning, tabs, strip, link, help, combo, group, check, radio, slider, spinner });
                var originalSpinnerBorder = spinner.BorderStyle;
                var originalGridBorder = grid.BorderStyle;
                var originalHeaderBorder = grid.ColumnHeadersBorderStyle;
                Color originalForm = form.BackColor, originalGrid = grid.DefaultCellStyle.BackColor, originalLink = link.LinkColor;
                bool originalHeaders = grid.EnableHeadersVisualStyles;
                Color originalHeaderSelection = grid.ColumnHeadersDefaultCellStyle.SelectionBackColor;
                Color originalRowSelection = grid.DefaultCellStyle.SelectionBackColor;
                Check(!originalHeaders, "Light configuration headers use neutral cell painting.");
                Check(Same(originalHeaderSelection, grid.ColumnHeadersDefaultCellStyle.BackColor), "Initial Light header is neutral.");
                Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionForeColor, grid.ColumnHeadersDefaultCellStyle.ForeColor), "Initial Light header text is neutral.");
                Color originalSectionBackground = sections.ComboBox.BackColor;
                ToolStripRenderMode originalRenderer = strip.RenderMode;
                var state = new ThemeFormState();
                if (!SystemInformation.HighContrast)
                    Check(combo.ArrowPalette == ThemePalette.LightChoices && spinner.ArrowPalette == ThemePalette.LightChoices &&
                        sections.ArrowPalette == ThemePalette.LightChoices, "Fresh Light dropdowns and spinners use shared arrows.");
                for (int i = 0; i < 2; i++)
                {
                    state.Apply(form, dark);
                    if (!SystemInformation.HighContrast)
                        Check(combo.ArrowPalette == dark && spinner.ArrowPalette == dark && sections.ArrowPalette == dark,
                            "Dark dropdowns and spinners use shared arrows.");
                    Check(Same(form.BackColor, dark.Window), "Dark window.");
                    Check(Same(grid.DefaultCellStyle.BackColor, dark.Input), "Dark grid.");
                    Check(!grid.EnableHeadersVisualStyles, "Themed grid headers.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionBackColor, dark.Button), "Neutral selected column header.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionForeColor, dark.Text), "Neutral selected header text.");
                    Check(Same(grid.DefaultCellStyle.SelectionBackColor, dark.Selection), "Data row selection remains blue.");
                    Check(sections.SelectedIndex == 1 && Same(sections.ComboBox.BackColor, dark.Input), "Section filter selection and dark background.");
                    Check(sections.ActivePalette == dark && sections.ComboBox.DrawMode == DrawMode.OwnerDrawFixed, "Themed section selector.");
                    Check(!ThemeComboBox.ShowSelectionAccent(DrawItemState.Selected | DrawItemState.ComboBoxEdit, true, false), "Collapsed filter remains neutral.");
                    Check(ThemeComboBox.ShowSelectionAccent(DrawItemState.Selected, true, false), "Open list selection stays highlighted.");
                    Check(ThemeComboBox.ShowSelectionAccent(DrawItemState.Selected | DrawItemState.ComboBoxEdit, false, false), "High Contrast selection semantics retained.");
                    Check(spinner.ActivePalette == dark && spinner.Value == -2 && spinner.Minimum == -5 && spinner.Maximum == 5 && spinner.BorderStyle == originalSpinnerBorder, "Spinner state and geometry preserved.");
                    using (var bitmap = new Bitmap(16, 20))
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        ThemeNumericUpDown.DrawSpinner(graphics, new Rectangle(0, 0, 16, 20), dark, true, new Point(-1, -1), false);
                        Check(Same(bitmap.GetPixel(0, 0), dark.Border) && Same(bitmap.GetPixel(3, 10), dark.Border), "Spinner frame and divider.");
                        Check(Same(bitmap.GetPixel(2, 2), dark.Button), "Spinner button surface.");
                    }
                    using (var bitmap = new Bitmap(100, 22))
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.White);
                        ThemeControlBorder.DrawComboOutline(graphics, new Rectangle(0, 0, 100, 22), dark.Border);
                        Check(Same(bitmap.GetPixel(0, 0), dark.Border) && Same(bitmap.GetPixel(99, 21), dark.Border), "Gray combo outline.");
                        Check(Same(bitmap.GetPixel(50, 11), Color.White), "Combo outline leaves contents intact.");
                    }
                    using (var bitmap = new Bitmap(100, 22))
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.White);
                        ThemeControlBorder.DrawComboButton(graphics, new Rectangle(0, 0, 100, 22), new Rectangle(82, 1, 17, 20), dark, true, false, false);
                        Check(Same(bitmap.GetPixel(82, 10), dark.Border), "Gray arrow separator.");
                        Check(Same(bitmap.GetPixel(85, 3), dark.Button), "Dark arrow surface.");
                        Check(Same(bitmap.GetPixel(50, 11), Color.White), "Arrow painting preserves text area.");
                        graphics.Clear(dark.Panel);
                        ThemeChoicePainter.DrawGlyph(graphics, new Rectangle(0, 0, 13, 13), dark, false, CheckState.Unchecked, true);
                        Check(Same(bitmap.GetPixel(6, 6), dark.Input), "Unchecked dark glyph.");
                        Check(Same(bitmap.GetPixel(0, 0), dark.ControlOutline), "Enabled glyph outline.");
                        ThemeChoicePainter.DrawGlyph(graphics, new Rectangle(0, 0, 13, 13), dark, false, CheckState.Unchecked, false);
                        Check(Same(bitmap.GetPixel(0, 0), dark.Border), "Disabled glyph outline.");
                        ThemeTrackBar.DrawTrack(graphics, new Rectangle(0, 0, 100, 22), new Rectangle(5, 10, 90, 4), new Rectangle(40, 2, 10, 18), dark, true);
                        Check(Same(bitmap.GetPixel(45, 5), dark.Selection), "Slider thumb uses selection accent.");
                        Check(Same(bitmap.GetPixel(1, 1), dark.Panel), "Slider background uses panel color.");
                        Check(Same(bitmap.GetPixel(40, 18), dark.Panel) && Same(bitmap.GetPixel(49, 18), dark.Panel), "Pointed thumb leaves lower corners unpainted.");
                        Check(Same(bitmap.GetPixel(44, 18), dark.Selection) && Same(bitmap.GetPixel(45, 18), dark.Selection), "Even-width thumb has a centered two-pixel tip.");
                        Check(Same(bitmap.GetPixel(44, 19), dark.Panel), "Thumb lower clearance.");
                        Check(Same(bitmap.GetPixel(20, 10), dark.ControlOutline) && Same(bitmap.GetPixel(20, 13), dark.ControlOutline), "Outlined slider track.");
                        Check(Same(bitmap.GetPixel(20, 11), dark.Input), "Recessed slider track.");
                        for (int y = 2; y < 20; y++)
                            for (int x = 40; x < 45; x++)
                                Check(Same(bitmap.GetPixel(x, y), bitmap.GetPixel(89 - x, y)), "Symmetric thumb raster.");
                        ThemeTrackBar.DrawTrack(graphics, new Rectangle(0, 0, 100, 22), new Rectangle(5, 10, 90, 4), new Rectangle(40, 2, 10, 18), dark, false);
                        Check(Same(bitmap.GetPixel(45, 5), dark.ControlOutline), "Disabled slider thumb.");
                        // Odd and even thumb widths at common display DPIs.
                        foreach (int dpi in new[] { 96, 144, 192 })
                        {
                            int width = 10 * dpi / 96;
                            int height = 18 * dpi / 96;
                            using (var surface = new Bitmap(160, 48))
                            {
                                surface.SetResolution(dpi, dpi);
                                using (var g = Graphics.FromImage(surface))
                                {
                                    var thumb = new Rectangle(40, 2, width, height);
                                    ThemeTrackBar.DrawTrack(g, new Rectangle(0, 0, 160, 48), Rectangle.Empty, thumb, dark, true);
                                    int tipY = thumb.Bottom - Math.Max(1, (int)Math.Round(dpi / 96f)) - 1;
                                    for (int y = thumb.Top; y < thumb.Bottom; y++)
                                        for (int x = 0; x < width / 2; x++)
                                            Check(Same(surface.GetPixel(thumb.Left + x, y), surface.GetPixel(thumb.Right - 1 - x, y)), "Scaled thumb symmetry.");
                                    Check(Same(surface.GetPixel(thumb.Left + (width - 1) / 2, tipY), dark.Selection), "Scaled centered tip.");
                                    Check(Same(surface.GetPixel(thumb.Left, tipY), dark.Panel), "Scaled taper clears corners.");
                                }
                            }
                        }
                    }
                    Check(check.ActivePalette == dark && radio.ActivePalette == dark && slider.ActivePalette == dark, "Themed choices and slider.");
                    Check(check.Checked && radio.Checked && slider.Value == 7 && slider.Minimum == 3 && slider.Maximum == 10, "Control state preserved.");
                    Check(grid.BorderStyle == BorderStyle.None && grid.ColumnHeadersBorderStyle == DataGridViewHeaderBorderStyle.Single, "Dark grid borders.");
                    Check(group.ActivePalette == dark, "Dark group frame.");
                    Check(tabs.DrawMode == TabDrawMode.OwnerDrawFixed && tabs.ActivePalette == dark, "Themed tabs.");
                    // Exercise the same dark client paint routine used by WM_PAINT.
                    // A real tab handle supplies the native header geometry.
                    var tabHandle = tabs.Handle;
                    Rectangle header = tabs.GetTabRect(0);
                    Check(header.Width > 0 && header.Right < tabs.Width - 4, "Tab header geometry.");
                    using (var bitmap = new Bitmap(tabs.Width, tabs.Height))
                    using (var graphics = Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.White);
                        tabs.DrawChrome(graphics, dark);
                        Check(Same(bitmap.GetPixel(tabs.Width - 4, header.Top + 1), dark.Panel), "Dark unused tab strip.");
                        Check(Same(bitmap.GetPixel(header.Right - 1, header.Top + header.Height / 2), dark.Border), "Gray tab header border.");
                    }
                    Check(combo.ActivePalette == dark && combo.FlatStyle == FlatStyle.Flat && combo.DrawMode == DrawMode.OwnerDrawFixed, "Themed dropdown.");
                    Check(combo.SelectedIndex == 0 && !combo.Enabled, "Disabled dropdown selection preserved.");
                    Check(strip.Renderer is ThemeStripRenderer && menu.DropDown.Renderer is ThemeStripRenderer, "Themed menu.");
                    Check(item.Checked, "Toolbar toggle state.");
                    Check(Same(warning.ForeColor, dark.Foreground(Color.DarkRed)), "Semantic warning.");
                    Check(Same(map.BackColor, Color.FromArgb(64, 64, 64)), "Map colors unchanged.");
                    Check(Same(gate.BackColor, Color.Maroon), "Gate status unchanged.");
                    Check((string)grid.Rows[0].Cells[0].Value == "20", "Grid data unchanged.");
                    state.Apply(form, new ThemePalette(true));
                    Check(check.ActivePalette.HighContrast && radio.ActivePalette.HighContrast && slider.ActivePalette.HighContrast, "High Contrast uses native control rendering.");
                    Check(spinner.ActivePalette.HighContrast && sections.ActivePalette.HighContrast, "High Contrast spin and section controls.");
                    Check(combo.ArrowPalette == null && spinner.ArrowPalette == null && sections.ArrowPalette == null,
                        "High Contrast arrows remain native.");
                    Check(Same(form.BackColor, SystemColors.Control), "High Contrast window.");
                    Check(Same(grid.DefaultCellStyle.ForeColor, SystemColors.WindowText), "High Contrast grid.");
                    Check(!grid.EnableHeadersVisualStyles, "High Contrast neutral header painting.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionBackColor, SystemColors.Control), "High Contrast header background stays neutral.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionForeColor, SystemColors.ControlText), "High Contrast header text stays neutral.");
                    Check(Same(grid.DefaultCellStyle.SelectionBackColor, SystemColors.Highlight), "High Contrast data selection uses system highlight.");
                    Check(Same(grid.DefaultCellStyle.SelectionForeColor, SystemColors.HighlightText), "High Contrast selected data text uses system highlight text.");
                    Check(grid.BorderStyle == originalGridBorder && group.ActivePalette.HighContrast, "High Contrast native borders.");
                    state.Apply(form, null);
                    Check(check.ActivePalette == null && radio.ActivePalette == null && slider.ActivePalette == null && check.Checked && radio.Checked && slider.Value == 7, "Light choices and slider restored without state changes.");
                    Check(spinner.ActivePalette == null && sections.ActivePalette == null && spinner.Value == -2 && spinner.BorderStyle == originalSpinnerBorder, "Light spin and section controls restored.");
                    Check(Same(form.BackColor, originalForm), "Light window restored.");
                    Check(Same(button.BackColor, Color.Linen) && !button.UseVisualStyleBackColor, "Original button restored.");
                    Check(Same(warning.ForeColor, Color.DarkRed), "Original warning restored.");
                    Check(Same(grid.DefaultCellStyle.BackColor, originalGrid) && grid.EnableHeadersVisualStyles == originalHeaders, "Original grid restored.");
                    Check(tabs.DrawMode == TabDrawMode.OwnerDrawFixed && tabs.ActivePalette == null, "Tab drawing mode remains stable.");
                    Check(group.ActivePalette == null && grid.BorderStyle == originalGridBorder && grid.ColumnHeadersBorderStyle == originalHeaderBorder, "Light borders restored.");
                    Check(combo.ActivePalette == null && combo.FlatStyle == originalFlat && combo.SelectedIndex == 0 && !combo.Enabled, "Light dropdown restored.");
                    if (!SystemInformation.HighContrast)
                        Check(combo.ArrowPalette == ThemePalette.LightChoices && spinner.ArrowPalette == ThemePalette.LightChoices &&
                            sections.ArrowPalette == ThemePalette.LightChoices, "Restored Light arrows use the shared renderer.");
                    Check(strip.RenderMode == originalRenderer && item.Checked, "Original toolbar restored.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionBackColor, originalHeaderSelection), "Original neutral header selection restored.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionBackColor, grid.ColumnHeadersDefaultCellStyle.BackColor), "Light header background remains neutral after theme switching.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionForeColor, grid.ColumnHeadersDefaultCellStyle.ForeColor), "Light header text remains neutral after theme switching.");
                    Check(Same(grid.DefaultCellStyle.SelectionBackColor, originalRowSelection), "Light data selection restored.");
                    Check(sections.SelectedIndex == 1 && Same(sections.ComboBox.BackColor, originalSectionBackground), "Original section control restored.");
                    Check(Same(link.LinkColor, originalLink), "Original link restored.");
                    Check(help.Text == "Help text" && help.ReadOnly, "Help text preserved.");
                }
            }
            Console.WriteLine("Theme preference, resolution and control restoration tests passed.");
        }
    }
}
