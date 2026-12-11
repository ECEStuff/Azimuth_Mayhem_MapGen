using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Keep native layout, hit testing and keyboard selection, but own the entire client painting pass. Use the same unraised header geometry in all themes.
    [ToolboxItem(false)]
    public class ThemeTabControl : TabControl
    {
        internal ThemePalette ActivePalette { get; set; }

        protected override void WndProc(ref Message m)
        {
            if (!IsHandleCreated || !UseCustomHeader)
            {
                base.WndProc(ref m);
                return;
            }
            if (m.Msg == 0x0014) // WM_ERASEBKGND: the paint pass fills the background.
            {
                m.Result = new IntPtr(1);
                return;
            }
            if (m.Msg == 0x000F) // WM_PAINT
            {
                var p = HeaderPalette;
                if (m.WParam != IntPtr.Zero)
                {
                    using (var graphics = Graphics.FromHdc(m.WParam)) DrawChrome(graphics, p);
                    m.Result = IntPtr.Zero;
                    return;
                }
                PaintData data;
                IntPtr hdc = BeginPaint(Handle, out data);
                if (hdc == IntPtr.Zero) { base.WndProc(ref m); return; }
                try
                {
                    using (var graphics = Graphics.FromHdc(hdc)) DrawChrome(graphics, p);
                }
                finally { EndPaint(Handle, ref data); }
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 0x0318 && m.WParam != IntPtr.Zero) // WM_PRINTCLIENT
            {
                using (var graphics = Graphics.FromHdc(m.WParam)) DrawChrome(graphics, HeaderPalette);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == 0x0128) Invalidate(); // WM_UPDATEUISTATE
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Invalidate();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            Invalidate();
        }

        internal bool HeaderFocusCue => Focused && ShowFocusCues;
        internal bool UseCustomHeader => LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode;
        // Light uses the shared palette even when no global palette is active.
        // Preserve OS colors if High Contrast changes before the next refresh.
        internal ThemePalette HeaderPalette => SystemInformation.HighContrast && (ActivePalette == null || !ActivePalette.HighContrast)
            ? new ThemePalette(true) : ActivePalette ?? ThemePalette.LightChoices;

        internal void DrawChrome(Graphics graphics, ThemePalette p)
        {
            var state = graphics.Save();
            try
            {
                // Child windows paint themselves; never cover an editing grid.
                foreach (Control child in Controls)
                    if (child.Visible) graphics.ExcludeClip(child.Bounds);
                using (var fill = new SolidBrush(p.Panel)) graphics.FillRectangle(fill, ClientRectangle);
                Rectangle frame = DisplayRectangle;
                frame.Inflate(1, 1);
                using (var border = new Pen(p.Border))
                    if (frame.Width > 0 && frame.Height > 0)
                        graphics.DrawRectangle(border, frame.X, frame.Y, frame.Width - 1, frame.Height - 1);
                for (int i = 0; i < TabCount; i++)
                {
                    if (i == SelectedIndex) continue;
                    DrawHeader(graphics, i, p);
                }
                if (SelectedIndex >= 0) DrawHeader(graphics, SelectedIndex, p);
            }
            finally { graphics.Restore(state); }
        }

        private void DrawHeader(Graphics graphics, int index, ThemePalette p)
        {
            Rectangle bounds = GetTabRect(index);
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            var state = index == SelectedIndex ? DrawItemState.Selected : DrawItemState.None;
            ThemeManager.DrawTabHeader(this, new DrawItemEventArgs(graphics, Font, bounds, index, state), p);
            using (var border = new Pen(p.Border))
                graphics.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PaintData
        {
            public IntPtr Hdc;
            public int Erase;
            public Rectangle PaintRect; // same layout as Win32 RECT (unused coordinates)
            public int Restore, IncUpdate;
            public int Reserved0, Reserved1, Reserved2, Reserved3, Reserved4, Reserved5, Reserved6, Reserved7;
        }

        [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintData data);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EndPaint(IntPtr hwnd, ref PaintData data);
    }
}
