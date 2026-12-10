using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Capture the existing Light appearance before changing any ancestor color.
    // Restore it rather than inventing a second set of light-mode defaults.
    internal sealed class ThemeFormState
    {
        private readonly List<Action> restore = new List<Action>();
        private readonly List<Action<ThemePalette>> style = new List<Action<ThemePalette>>();
        private readonly HashSet<Control> captured = new HashSet<Control>();

        internal void Apply(Form form, ThemePalette palette)
        {
            form.SuspendLayout();
            try
            {
                foreach (Action action in restore) action();
                restore.Clear(); style.Clear(); captured.Clear();
                if (palette == null) return;
                Capture(form);
                foreach (var action in style) action(palette);
            }
            finally
            {
                form.ResumeLayout(true);
                form.Invalidate(true);
            }
        }

        private void Capture(Control control)
        {
            if (!captured.Add(control)) return;
            // The map is a data visualization, and gate buttons are semantic indicators.
            if (control is PictureBox || control is Button && control.Name.StartsWith("btnGate", StringComparison.Ordinal)) return;

            Color back = control.BackColor;
            Color fore = ThemeManager.OriginalForeground(control, control.ForeColor);
            restore.Add(() =>
            {
                control.BackColor = back;
                control.ForeColor = ThemeManager.OriginalForeground(control, fore);
            });
            style.Add(p =>
            {
                bool input = control is TextBoxBase || control is ComboBox || control is ListBox || control is UpDownBase;
                // Preserve transparency of labels (and their underlying themed containers).
                control.BackColor = back == Color.Transparent ? Color.Transparent : input ? p.Input
                    : control is Button ? p.Button : control is Form ? p.Window : p.Panel;
                control.ForeColor = p.Foreground(ThemeManager.OriginalForeground(control, fore));
                if (p.HighContrast && input) control.ForeColor = SystemColors.WindowText;
            });

            if (control is ThemeCheckBox check)
            {
                restore.Add(() => { check.ActivePalette = null; check.Invalidate(); });
                style.Add(p => { check.ActivePalette = p; check.Invalidate(); });
            }
            if (control is ThemeRadioButton radio)
            {
                restore.Add(() => { radio.ActivePalette = null; radio.Invalidate(); });
                style.Add(p => { radio.ActivePalette = p; radio.Invalidate(); });
            }
            if (control is ThemeTrackBar slider)
            {
                restore.Add(() => { slider.ActivePalette = null; slider.Invalidate(); });
                style.Add(p => { slider.ActivePalette = p; slider.Invalidate(); });
            }
            if (control is ThemeNumericUpDown spinner)
            {
                restore.Add(() => spinner.ActivePalette = null);
                style.Add(p => spinner.ActivePalette = p);
            }
            if (control is ThemeGroupBox group)
            {
                restore.Add(() => { group.ActivePalette = null; group.Invalidate(); });
                style.Add(p => { group.ActivePalette = p; group.Invalidate(); });
            }
            if (control is TextBoxBase || control is ListBox || control is UpDownBase || control is Panel ||
                control is ComboBox || control is TabControl)
            {
                ThemeControlBorder border = null;
                restore.Add(() => { if (border != null) { border.Dispose(); border = null; } });
                style.Add(p => { if (!p.HighContrast) border = new ThemeControlBorder(control, p); });
            }
            if (control is ThemeComboBox combo)
            {
                FlatStyle originalFlat = combo.FlatStyle;
                restore.Add(() => { combo.ActivePalette = null; combo.FlatStyle = originalFlat; combo.Invalidate(); });
                style.Add(p =>
                {
                    combo.ActivePalette = p;
                    combo.FlatStyle = p.HighContrast ? originalFlat : FlatStyle.Flat;
                    combo.Invalidate();
                });
            }
            if (control is ThemeTabControl tabs)
            {
                restore.Add(() => { tabs.ActivePalette = null; tabs.Invalidate(); });
                style.Add(p => { tabs.ActivePalette = p; tabs.Invalidate(); });
            }

            if (control is ButtonBase button)
            {
                bool visual = button.UseVisualStyleBackColor;
                FlatStyle flat = button.FlatStyle;
                Color border = button.FlatAppearance.BorderColor;
                Color mouseOver = button.FlatAppearance.MouseOverBackColor;
                Color mouseDown = button.FlatAppearance.MouseDownBackColor;
                restore.Add(() =>
                {
                    button.FlatStyle = flat;
                    button.FlatAppearance.BorderColor = border;
                    button.FlatAppearance.MouseOverBackColor = mouseOver;
                    button.FlatAppearance.MouseDownBackColor = mouseDown;
                    button.UseVisualStyleBackColor = visual;
                });
                style.Add(p =>
                {
                    button.UseVisualStyleBackColor = false;
                    if (button is Button && !p.HighContrast)
                    {
                        button.FlatStyle = FlatStyle.Flat;
                        button.FlatAppearance.BorderColor = p.Border;
                        button.FlatAppearance.MouseOverBackColor = p.Input;
                        button.FlatAppearance.MouseDownBackColor = p.Window;
                    }
                    else if (p.HighContrast) button.UseVisualStyleBackColor = true;
                });
            }
            if (control is LinkLabel link)
            {
                Color normal = link.LinkColor, visited = link.VisitedLinkColor, active = link.ActiveLinkColor, disabled = link.DisabledLinkColor;
                restore.Add(() => { link.LinkColor = normal; link.VisitedLinkColor = visited; link.ActiveLinkColor = active; link.DisabledLinkColor = disabled; });
                style.Add(p =>
                {
                    link.LinkColor = p.HighContrast ? SystemColors.HotTrack : Color.FromArgb(155, 205, 255);
                    link.VisitedLinkColor = p.HighContrast ? SystemColors.HotTrack : Color.FromArgb(220, 177, 255);
                    link.ActiveLinkColor = p.HighContrast ? SystemColors.HotTrack : Color.White;
                    link.DisabledLinkColor = p.Muted;
                });
            }
            if (control is TabPage page)
            {
                bool visual = page.UseVisualStyleBackColor;
                restore.Add(() => page.UseVisualStyleBackColor = visual);
                style.Add(p => page.UseVisualStyleBackColor = false);
            }
            if (control is DataGridView grid)
            {
                CaptureGrid(grid);
                return; // Native scrollbars and transient editing controls are not ordinary children.
            }
            if (control is ToolStrip strip) CaptureStrip(strip);
            // Native composite controls manage their own child widgets.
            if (control is ComboBox || control is UpDownBase || control is ToolStrip) return;
            foreach (Control child in control.Controls) Capture(child);
        }

        private void CaptureGrid(DataGridView grid)
        {
            Color background = grid.BackgroundColor, line = grid.GridColor;
            bool headers = grid.EnableHeadersVisualStyles;
            BorderStyle outerBorder = grid.BorderStyle;
            var columnBorder = grid.ColumnHeadersBorderStyle;
            var rowBorder = grid.RowHeadersBorderStyle;
            var normal = grid.DefaultCellStyle.Clone();
            var rows = grid.RowsDefaultCellStyle.Clone();
            var alternate = grid.AlternatingRowsDefaultCellStyle.Clone();
            var columnHeader = grid.ColumnHeadersDefaultCellStyle.Clone();
            var rowHeader = grid.RowHeadersDefaultCellStyle.Clone();
            DataGridViewEditingControlShowingEventHandler handler = null;
            restore.Add(() =>
            {
                if (handler != null) grid.EditingControlShowing -= handler;
                grid.BackgroundColor = background; grid.GridColor = line;
                grid.EnableHeadersVisualStyles = headers;
                grid.BorderStyle = outerBorder;
                grid.ColumnHeadersBorderStyle = columnBorder;
                grid.RowHeadersBorderStyle = rowBorder;
                grid.DefaultCellStyle = normal; grid.RowsDefaultCellStyle = rows;
                grid.AlternatingRowsDefaultCellStyle = alternate;
                grid.ColumnHeadersDefaultCellStyle = columnHeader; grid.RowHeadersDefaultCellStyle = rowHeader;
                if (grid.EditingControl != null && grid.CurrentCell != null)
                {
                    grid.EditingControl.BackColor = grid.CurrentCell.InheritedStyle.BackColor;
                    grid.EditingControl.ForeColor = grid.CurrentCell.InheritedStyle.ForeColor;
                }
            });
            style.Add(p =>
            {
                grid.BackgroundColor = p.Panel; grid.GridColor = p.Border;
                grid.EnableHeadersVisualStyles = false;
                if (!p.HighContrast)
                {
                    // The enclosing tab chrome supplies the outer frame.
                    grid.BorderStyle = BorderStyle.None;
                    grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                    grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                }
                Color inputText = p.HighContrast ? SystemColors.WindowText : p.Text;
                SetCellColors(grid.DefaultCellStyle, p.Input, inputText, p);
                SetCellColors(grid.RowsDefaultCellStyle, p.Input, inputText, p);
                SetCellColors(grid.AlternatingRowsDefaultCellStyle, p.HighContrast ? p.Input : p.Panel, inputText, p);
                SetCellColors(grid.ColumnHeadersDefaultCellStyle, p.Button, p.Text, p);
                SetCellColors(grid.RowHeadersDefaultCellStyle, p.Button, p.Text, p);
                // Header chrome is not a selected data row, including in High Contrast. Use the current palette's normal header colors.
                grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = p.Button;
                grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = p.Text;
                handler = (s, e) => { e.Control.BackColor = p.Input; e.Control.ForeColor = inputText; };
                grid.EditingControlShowing += handler;
                if (grid.EditingControl != null)
                {
                    grid.EditingControl.BackColor = p.Input; grid.EditingControl.ForeColor = inputText;
                }
            });
        }

        private static void SetCellColors(DataGridViewCellStyle style, Color background, Color foreground, ThemePalette p)
        {
            style.BackColor = background; style.ForeColor = foreground;
            style.SelectionBackColor = p.Selection; style.SelectionForeColor = p.SelectionText;
        }

        private void CaptureStrip(ToolStrip strip)
        {
            ToolStripRenderMode mode = strip.RenderMode;
            ToolStripRenderer renderer = strip.Renderer;
            restore.Add(() =>
            {
                if (mode == ToolStripRenderMode.Custom) strip.Renderer = renderer;
                else strip.RenderMode = mode;
            });
            style.Add(p => strip.Renderer = new ThemeStripRenderer(p));
            // Overflow is a separate popup and is not in strip.Items.
            // Capture its original colors and renderer just like a normal submenu.
            if (!(strip is ToolStripDropDown) && strip.CanOverflow)
                Capture(strip.OverflowButton.DropDown);
            foreach (ToolStripItem item in strip.Items)
            {
                Color original = ThemeManager.OriginalForeground(item, item.ForeColor);
                restore.Add(() => item.ForeColor = ThemeManager.OriginalForeground(item, original));
                style.Add(p => item.ForeColor = p.Foreground(ThemeManager.OriginalForeground(item, original)));
                if (item is ThemeToolStripComboBox themedCombo)
                {
                    restore.Add(() => themedCombo.ActivePalette = null);
                    style.Add(p => themedCombo.ActivePalette = p);
                }
                if (item is ToolStripControlHost host) Capture(host.Control);
                if (item is ToolStripDropDownItem menu && menu.HasDropDownItems) Capture(menu.DropDown);
            }
        }
    }
}
