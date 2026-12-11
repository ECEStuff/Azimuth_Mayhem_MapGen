using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Best effort: the dark Explorer subclass is not guaranteed for every control/OS.
    // Do not change scroll positions, styles, process-wide settings or native window procedures.
    internal sealed class ThemeScrollBar : IDisposable
    {
        private readonly Control control;
        private bool applied;
        private bool disposed;

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SetWindowTheme(IntPtr hwnd, string subAppName, string subIdList);

        internal static bool Supports(Control control)
        {
            return control is ScrollBar || control is ListBox || control is TreeView || control is ListView ||
                control is TextBoxBase text && text.Multiline ||
                control is ScrollableControl container && container.AutoScroll;
        }

        internal ThemeScrollBar(Control control)
        {
            this.control = control;
            control.HandleCreated += OnHandleCreated;
            control.HandleDestroyed += OnHandleDestroyed;
            control.Disposed += OnDisposed;
            Apply();
        }

        private void OnHandleCreated(object sender, EventArgs e) { Apply(); }
        private void OnHandleDestroyed(object sender, EventArgs e) { applied = false; }
        private void OnDisposed(object sender, EventArgs e) { Dispose(); }

        private void Apply()
        {
            if (disposed || applied || !control.IsHandleCreated || control.IsDisposed || control.Disposing ||
                !Application.RenderWithVisualStyles || SystemInformation.HighContrast) return;
            applied = TrySetTheme(control.Handle, "DarkMode_Explorer");
        }

        private static bool TrySetTheme(IntPtr handle, string theme)
        {
            try { return SetWindowTheme(handle, theme, null) >= 0; }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
            catch (BadImageFormatException) { return false; }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            control.HandleCreated -= OnHandleCreated;
            control.HandleDestroyed -= OnHandleDestroyed;
            control.Disposed -= OnDisposed;
            // NULL/NULL removes our per-window override; native Light/High Contrast takes over.
            if (applied && control.IsHandleCreated && !control.IsDisposed && !control.Disposing)
                TrySetTheme(control.Handle, null);
            applied = false;
        }
    }
}
