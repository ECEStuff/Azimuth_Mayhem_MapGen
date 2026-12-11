using System;
using System.Linq;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using Microsoft.Win32;

namespace Azimuth
{
    // The preference is portable. OS appearance is read only, never written.
    internal static class ThemeManager
    {
        private const string Setting = "Theme";
        private static readonly ConditionalWeakTable<Form, ThemeFormState> States = new ConditionalWeakTable<Form, ThemeFormState>();
        private static readonly ConditionalWeakTable<object, Tuple<Color>> SemanticColors = new ConditionalWeakTable<object, Tuple<Color>>();
        private static Timer timer;
        private static int effective;
        internal static AppearanceMode Mode { get; private set; } = AppearanceMode.Light;
        internal static ThemePalette Palette { get; private set; }

        internal static AppearanceMode ParseMode(string value)
        {
            if (string.Equals(value, "Dark", StringComparison.OrdinalIgnoreCase)) return AppearanceMode.Dark;
            if (string.Equals(value, "System", StringComparison.OrdinalIgnoreCase)) return AppearanceMode.System;
            return AppearanceMode.Light;
        }

        // 0: original appearance, 1: dark, 2: OS high contrast.
        internal static int Resolve(AppearanceMode mode, bool windowsDark, bool highContrast)
        {
            return highContrast ? 2 : (mode == AppearanceMode.Dark || (mode == AppearanceMode.System && windowsDark)) ? 1 : 0;
        }

        private static bool WindowsDark()
        {
            try
            {
                object value = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
                return value is int && (int)value == 0;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
            { return false; }
        }

        internal static void Start()
        {
            Mode = ParseMode(ApplicationSettings.Current.Get(Setting));
            Refresh();
            // WinForms timer keeps all control changes on the UI thread, including modal dialogs.
            timer = new Timer { Interval = 1000 };
            timer.Tick += (s, e) => Refresh();
            timer.Start();
            Application.ApplicationExit += (s, e) => { timer.Stop(); timer.Dispose(); };
        }

        internal static void Select(AppearanceMode mode)
        {
            if (mode == Mode) return;
            ApplicationSettings.Current.Set(Setting, mode.ToString());
            Mode = mode;
            Refresh();
        }

        private static void Refresh()
        {
            int next = Resolve(Mode, Mode == AppearanceMode.System && WindowsDark(), SystemInformation.HighContrast);
            if (next == effective) return;
            effective = next;
            Palette = next == 0 ? null : new ThemePalette(next == 2);
            foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
                Apply(form);
        }

        // No dynamically created visual controls. Attach after InitializeComponent.
        // Load is not raised by the WinForms designer.
        internal static void Attach(Form form)
        {
            form.Load += (s, e) => Apply(form, onLoad: true);
            form.HandleCreated += (s, e) => { if (States.TryGetValue(form, out _)) ThemeWindowFrame.Apply(form, effective == 1); };
        }

        // Call after dialog data and localization are initialized, before ShowDialog.
        internal static void PrepareForShow(Form form)
        {
            if (form.IsDisposed || form.Disposing) return;
            if (Palette == null && !States.TryGetValue(form, out _)) return;
            var state = States.GetValue(form, f => new ThemeFormState());
            state.PrepareForShow(form, Palette);
            // If the native handle does not yet exist, Attach's HandleCreated handler styles it.
            ThemeWindowFrame.Apply(form, effective == 1);
        }

        private static void Apply(Form form, bool onLoad = false)
        {
            if (form.IsDisposed || form.Disposing) return;
            if (Palette == null && !States.TryGetValue(form, out _)) return;
            var state = States.GetValue(form, f => new ThemeFormState());
            if (onLoad) state.ApplyOnLoad(form, Palette);
            else state.Apply(form, Palette);
            ThemeWindowFrame.Apply(form, effective == 1);
        }

        // The configuration tab headers are always owner-drawn. Switching the native
        // DrawMode while a cell is being edited could recreate the tab window handle.
        internal static void DrawTabHeader(TabControl tabs, DrawItemEventArgs e, ThemePalette paintPalette = null)
        {
            if (e.Index < 0 || e.Index >= tabs.TabCount) return;
            var page = tabs.TabPages[e.Index];
            bool selected = e.Index == tabs.SelectedIndex;
            var palette = paintPalette ?? (tabs is ThemeTabControl themed
                ? (themed.UseCustomHeader ? themed.HeaderPalette : null) : Palette);
            if (palette == null)
            {
                // Native owner-draw fallback (e.g. designer). The runtime chrome supplies an explicit palette in every appearance mode.
                if (TabRenderer.IsSupported)
                    TabRenderer.DrawTabItem(e.Graphics, e.Bounds,
                        !page.Enabled ? TabItemState.Disabled : selected ? TabItemState.Selected : TabItemState.Normal);
                else
                    ControlPaint.DrawButton(e.Graphics, e.Bounds, selected ? ButtonState.Normal : ButtonState.Flat);
                TextRenderer.DrawText(e.Graphics, page.Text, tabs.Font, e.Bounds,
                    page.Enabled ? SystemColors.ControlText : SystemColors.GrayText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (selected && tabs.Focused) ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds);
                return;
            }
            bool focus = selected && (tabs is ThemeTabControl custom ? custom.HeaderFocusCue : tabs.Focused);
            DrawFlatTabHeader(e.Graphics, e.Bounds, tabs.Font, page.Text, palette, selected, page.Enabled, focus);
        }

        internal static void DrawFlatTabHeader(Graphics graphics, Rectangle bounds, Font font, string caption,
            ThemePalette palette, bool selected, bool enabled, bool focus)
        {
            if (bounds.Width < 1 || bounds.Height < 1) return;
            // High Contrast keeps the user's full system selection colors, but not the native raised/expanded selected-tab outline.
            bool fullHighlight = palette.HighContrast && selected && enabled;
            Color back = fullHighlight ? palette.Selection : palette.Panel;
            Color fore = !enabled ? palette.Muted : fullHighlight ? palette.SelectionText : palette.Text;
            using (var fill = new SolidBrush(back)) graphics.FillRectangle(fill, bounds);

            // Reserve the same space for all headers, so the text never shifts when selection changes. The indicator stays within the tab bounds.
            int height = Math.Max(1, (int)Math.Round(3 * graphics.DpiY / 96f));
            int inset = Math.Max(2, (int)Math.Round(4 * graphics.DpiX / 96f));
            height = Math.Min(height, Math.Max(1, bounds.Height / 4));
            var textBounds = Rectangle.FromLTRB(bounds.Left + 1, bounds.Top + 1,
                bounds.Right - 1, Math.Max(bounds.Top + 1, bounds.Bottom - height - 1));
            if (textBounds.Width > 0 && textBounds.Height > 0)
            {
                TextRenderer.DrawText(graphics, caption, font, textBounds, fore,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (focus && enabled) ControlPaint.DrawFocusRectangle(graphics, textBounds, fore, back);
            }
            if (selected && enabled && !palette.HighContrast && bounds.Width > 2 * inset && bounds.Height > height + 1)
                using (var accent = new SolidBrush(palette.Selection))
                    graphics.FillRectangle(accent, bounds.Left + inset, bounds.Bottom - height - 1,
                        bounds.Width - 2 * inset, height);
        }

        // Dynamic labels retain their current semantic state across theme switches.
        internal static Color OriginalForeground(object target, Color fallback)
        {
            return SemanticColors.TryGetValue(target, out var color) ? color.Item1 : fallback;
        }

        private static Color Remember(object target, Color color)
        {
            SemanticColors.Remove(target);
            SemanticColors.Add(target, Tuple.Create(color));
            return Palette == null ? color : Palette.Foreground(color);
        }

        internal static void SetForeground(Control control, Color color) { control.ForeColor = Remember(control, color); }
        internal static void SetForeground(ToolStripItem item, Color color) { item.ForeColor = Remember(item, color); }
    }
}
