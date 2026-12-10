using System;
using System.Drawing;
using System.IO;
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
            TestOverflow(dark);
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
                for (int i = 0; i < 2; i++)
                {
                    state.Apply(form, dark);
                    Check(Same(form.BackColor, dark.Window), "Dark window.");
                    Check(Same(grid.DefaultCellStyle.BackColor, dark.Input), "Dark grid.");
                    Check(!grid.EnableHeadersVisualStyles, "Themed grid headers.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionBackColor, dark.Button), "Neutral selected column header.");
                    Check(Same(grid.ColumnHeadersDefaultCellStyle.SelectionForeColor, dark.Text), "Neutral selected header text.");
                    Check(Same(grid.DefaultCellStyle.SelectionBackColor, dark.Selection), "Data row selection remains blue.");
                    Check(sections.SelectedIndex == 1 && Same(sections.ComboBox.BackColor, dark.Input), "Section filter selection and dark background.");
                    Check(sections.ActivePalette == dark && sections.ComboBox.DrawMode == DrawMode.OwnerDrawFixed, "Themed section selector.");
                    Check(!ThemeToolStripComboBox.ShowSelectionAccent(DrawItemState.Selected | DrawItemState.ComboBoxEdit, true, false), "Dark collapsed filter remains neutral.");
                    Check(ThemeToolStripComboBox.ShowSelectionAccent(DrawItemState.Selected, true, false), "Open list selection stays highlighted.");
                    Check(ThemeToolStripComboBox.ShowSelectionAccent(DrawItemState.Selected | DrawItemState.ComboBoxEdit, false, false), "Native selection semantics retained outside Dark.");
                    Check(spinner.ActivePalette == dark && spinner.Value == -2 && spinner.Minimum == -5 && spinner.Maximum == 5, "Spinner state preserved.");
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
                        Check(Same(bitmap.GetPixel(40, 19), dark.Panel) && Same(bitmap.GetPixel(49, 19), dark.Panel), "Pointed thumb leaves lower corners unpainted.");
                        Check(Same(bitmap.GetPixel(44, 19), dark.ControlOutline), "Pointed thumb tip.");
                        Check(Same(bitmap.GetPixel(20, 11), dark.ControlOutline), "Gray slider track.");
                        ThemeTrackBar.DrawTrack(graphics, new Rectangle(0, 0, 100, 22), new Rectangle(5, 10, 90, 4), new Rectangle(40, 2, 10, 18), dark, false);
                        Check(Same(bitmap.GetPixel(45, 5), dark.Button), "Disabled slider thumb.");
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
                    Check(spinner.ActivePalette == null && sections.ActivePalette == null && spinner.Value == -2, "Light spin and section controls restored.");
                    Check(Same(form.BackColor, originalForm), "Light window restored.");
                    Check(Same(button.BackColor, Color.Linen) && !button.UseVisualStyleBackColor, "Original button restored.");
                    Check(Same(warning.ForeColor, Color.DarkRed), "Original warning restored.");
                    Check(Same(grid.DefaultCellStyle.BackColor, originalGrid) && grid.EnableHeadersVisualStyles == originalHeaders, "Original grid restored.");
                    Check(tabs.DrawMode == TabDrawMode.OwnerDrawFixed && tabs.ActivePalette == null, "Tab drawing mode remains stable.");
                    Check(group.ActivePalette == null && grid.BorderStyle == originalGridBorder && grid.ColumnHeadersBorderStyle == originalHeaderBorder, "Light borders restored.");
                    Check(combo.ActivePalette == null && combo.FlatStyle == originalFlat && combo.SelectedIndex == 0 && !combo.Enabled, "Light dropdown restored.");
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
