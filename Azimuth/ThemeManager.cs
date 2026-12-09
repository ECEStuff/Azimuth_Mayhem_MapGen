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
            form.Load += (s, e) => Apply(form);
            form.HandleCreated += (s, e) => { if (States.TryGetValue(form, out _)) ThemeWindowFrame.Apply(form, effective == 1); };
        }

        private static void Apply(Form form)
        {
            if (form.IsDisposed || form.Disposing) return;
            if (Palette == null && !States.TryGetValue(form, out _)) return;
            var state = States.GetValue(form, f => new ThemeFormState());
            state.Apply(form, Palette);
            ThemeWindowFrame.Apply(form, effective == 1);
        }

        // The configuration tab headers are always owner-drawn. Switching the native
        // DrawMode while a cell is being edited could recreate the tab window handle.
        internal static void DrawTabHeader(TabControl tabs, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= tabs.TabCount) return;
            var page = tabs.TabPages[e.Index];
            bool selected = e.Index == tabs.SelectedIndex;
            var palette = tabs is ThemeTabControl themed ? themed.ActivePalette : Palette;
            Color text;
            if (palette == null)
            {
                if (TabRenderer.IsSupported)
                    TabRenderer.DrawTabItem(e.Graphics, e.Bounds,
                        !page.Enabled ? TabItemState.Disabled : selected ? TabItemState.Selected : TabItemState.Normal);
                else
                    ControlPaint.DrawButton(e.Graphics, e.Bounds, selected ? ButtonState.Normal : ButtonState.Flat);
                text = page.Enabled ? SystemColors.ControlText : SystemColors.GrayText;
            }
            else
            {
                using (var fill = new SolidBrush(selected ? palette.Selection : palette.Panel))
                    e.Graphics.FillRectangle(fill, e.Bounds);
                text = selected ? palette.SelectionText : page.Enabled ? palette.Text : palette.Muted;
            }
            TextRenderer.DrawText(e.Graphics, page.Text, tabs.Font, e.Bounds, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if (selected && tabs.Focused) ControlPaint.DrawFocusRectangle(e.Graphics, e.Bounds);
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
