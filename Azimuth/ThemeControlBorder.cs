using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Non-editable combos own their collapsed client paint in both normal themes.
    // Light composes native client rendering and the shared chevron off-screen; Dark owns the entire face.
    // Native input, popup lists, High Contrast and other controls retain their existing paths.
    internal sealed class ThemeControlBorder : NativeWindow, IDisposable
    {
        private readonly Control control;
        private readonly ComboBox combo;
        private readonly Func<ThemePalette> getPalette;
        private bool disposed;
        private int hoverPart = -1;

        internal ThemeControlBorder(Control control, ThemePalette palette) : this(control, () => palette) { }

        // Themed combo controls own this hook for their lifetime, including native Light.
        internal ThemeControlBorder(Control control, Func<ThemePalette> getPalette)
        {
            this.control = control;
            this.getPalette = getPalette;
            combo = control as ComboBox;
            if (combo != null)
            {
                combo.SelectedIndexChanged += OnComboChanged;
                combo.TextChanged += OnComboChanged;
                combo.DropDown += OnComboChanged;
                combo.DropDownClosed += OnComboChanged;
                combo.FontChanged += OnComboChanged;
            }
            control.HandleCreated += OnHandleCreated;
            control.HandleDestroyed += OnHandleDestroyed;
            control.Disposed += OnDisposed;
            if (control.IsHandleCreated) Attach();
        }

        private void OnComboChanged(object sender, EventArgs e)
        {
            if (!disposed && Handle != IntPtr.Zero && UsesBufferedComboFace(combo.DropDownStyle, getPalette()))
                control.Invalidate();
        }
        private void OnDisposed(object sender, EventArgs e) { Dispose(); }
        private void OnHandleCreated(object sender, EventArgs e) { Attach(); }
        private void OnHandleDestroyed(object sender, EventArgs e)
        {
            hoverPart = -1;
            if (Handle != IntPtr.Zero) ReleaseHandle();
        }
        private void Attach()
        {
            if (disposed || LicenseManager.UsageMode == LicenseUsageMode.Designtime ||
                (control.Site != null && control.Site.DesignMode)) return;
            if (Handle != IntPtr.Zero) ReleaseHandle();
            AssignHandle(control.Handle);
            InvalidateFrame();
            if (combo != null) control.Invalidate();
        }
        internal void Refresh()
        {
            if (!disposed && Handle != IntPtr.Zero)
            {
                hoverPart = -1;
                InvalidateFrame();
                if (combo != null) control.Invalidate();
            }
        }
        private void InvalidateFrame()
        {
            if (control.IsHandleCreated && !control.IsDisposed && !control.Disposing)
                RedrawWindow(control.Handle, IntPtr.Zero, IntPtr.Zero, 0x0401); // FRAME | INVALIDATE
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            control.Disposed -= OnDisposed;
            control.HandleCreated -= OnHandleCreated;
            control.HandleDestroyed -= OnHandleDestroyed;
            if (combo != null)
            {
                combo.SelectedIndexChanged -= OnComboChanged;
                combo.TextChanged -= OnComboChanged;
                combo.DropDown -= OnComboChanged;
                combo.DropDownClosed -= OnComboChanged;
                combo.FontChanged -= OnComboChanged;
            }
            if (Handle != IntPtr.Zero) ReleaseHandle();
            InvalidateFrame();
            if (combo != null && !control.IsDisposed && !control.Disposing) control.Invalidate();
        }
        protected override void WndProc(ref Message m)
        {
            // Take ownership before native WM_PAINT, so neither theme displays an
            // intermediate native arrow. Do not intercept the native popup HWND.
            if (!disposed && Handle != IntPtr.Zero && combo != null &&
                (m.Msg == 0x000F || m.Msg == 0x0014 || m.Msg == 0x0318))
            {
                var active = getPalette();
                if (UsesBufferedComboFace(combo.DropDownStyle, active))
                {
                    if (m.Msg == 0x0014) // WM_ERASEBKGND: the buffered face fills every pixel.
                    {
                        m.Result = new IntPtr(1);
                        return;
                    }
                    if (m.Msg == 0x000F && PaintBufferedCombo(active, m.WParam))
                    {
                        m.Result = IntPtr.Zero;
                        return;
                    }
                    if (m.Msg == 0x0318 && m.WParam != IntPtr.Zero) // WM_PRINTCLIENT
                    {
                        PaintComboToDC(m.WParam, active);
                        m.Result = IntPtr.Zero;
                        return;
                    }
                }
            }
            base.WndProc(ref m);
            // Query the palette only on relevant paint/input messages, not on every native message.
            if (Handle == IntPtr.Zero || disposed) return;
            switch (m.Msg)
            {
                case 0x000F: case 0x0085: case 0x0086: case 0x0100: case 0x0101:
                case 0x0200: case 0x02A1: case 0x02A3: case 0x0007: case 0x0008:
                case 0x000A: case 0x0201: case 0x0202: case 0x014F: case 0x0318:
                case 0x0128: case 0x0205: case 0x0215: case 0x0005:
                    break;
                default: return;
            }
            var p = getPalette();
            if (p == null || p.HighContrast) return;
            bool light = ReferenceEquals(p, ThemePalette.LightChoices);
            if (!light && (m.Msg == 0x0085 || m.Msg == 0x0086 || m.Msg == 0x000F))
                PaintBorder(p.Border);
            if (combo == null || combo.DropDownStyle != ComboBoxStyle.DropDownList) return;
            if (UsesBufferedComboFace(combo.DropDownStyle, p))
            {
                // Never draw directly to the screen on hover. Let a normal paint
                // compose the whole face. Native input messages still run above.
                if (m.Msg == 0x0200)
                {
                    Rectangle button;
                    bool pressed;
                    int part = TryGetComboButton(Handle, out button, out pressed) &&
                        button.Contains(combo.PointToClient(Control.MousePosition)) ? 1 : 0;
                    if (part != hoverPart) { hoverPart = part; control.Invalidate(); }
                }
                else if (m.Msg == 0x02A3) { hoverPart = -1; control.Invalidate(); }
                else if (m.Msg != 0x000F && m.Msg != 0x0318 && m.Msg != 0x0085 && m.Msg != 0x0086)
                    control.Invalidate();
                return;
            }
        }

        internal static bool UsesBufferedComboFace(ComboBoxStyle style, ThemePalette p)
        {
            return style == ComboBoxStyle.DropDownList && p != null && !p.HighContrast;
        }

        private bool PaintBufferedCombo(ThemePalette p, IntPtr suppliedDC)
        {
            if (suppliedDC != IntPtr.Zero)
            {
                PaintComboToDC(suppliedDC, p);
                return true;
            }
            IntPtr hwnd = Handle;
            PaintStruct paint;
            IntPtr dc = BeginPaint(hwnd, out paint);
            if (dc == IntPtr.Zero) return false;
            try { PaintComboToDC(dc, p); }
            finally { EndPaint(hwnd, ref paint); }
            return true;
        }

        private void PaintComboToDC(IntPtr dc, ThemePalette p)
        {
            Rectangle bounds = control.ClientRectangle;
            if (bounds.Width < 1 || bounds.Height < 1) return;
            if (ReferenceEquals(p, ThemePalette.LightChoices))
            {
                PaintLightComboToDC(dc, bounds, p);
                return;
            }
            bool rtl = combo.RightToLeft == RightToLeft.Yes;
            var info = new ComboInfo { Size = Marshal.SizeOf(typeof(ComboInfo)) };
            bool found = GetComboBoxInfo(Handle, ref info);
            Rectangle button = found ? Rectangle.FromLTRB(info.Button.Left, info.Button.Top, info.Button.Right, info.Button.Bottom) : Rectangle.Empty;
            Rectangle item = found ? Rectangle.FromLTRB(info.Item.Left, info.Item.Top, info.Item.Right, info.Item.Bottom) : Rectangle.Empty;
            if (button.Width <= 0 || button.Height <= 0)
            {
                int w = Math.Min(SystemInformation.VerticalScrollBarWidth, Math.Max(1, bounds.Width / 2));
                button = new Rectangle(rtl ? 1 : bounds.Width - w, 1, w - 1, Math.Max(0, bounds.Height - 2));
            }
            bool pressed = found && (info.ButtonState & 8) != 0;
            bool focused = combo.Focused && !combo.DroppedDown;
            // Respect keyboard focus-cue visibility (UISF_HIDEFOCUS).
            bool focusCue = focused && (SendMessage(Handle, 0x0129, IntPtr.Zero, IntPtr.Zero).ToInt64() & 1) == 0;
            string text = combo.SelectedIndex >= 0 ? combo.GetItemText(combo.SelectedItem) : combo.Text;
            using (var target = Graphics.FromHdc(dc))
            using (var buffer = BufferedGraphicsManager.Current.Allocate(target, bounds))
            {
                DrawCollapsedCombo(buffer.Graphics, bounds, button, item, p, combo.Font, text,
                    combo.Enabled, pressed, rtl, focusCue);
                buffer.Render(target);
            }
        }

        // One complete opaque frame, usable for both real paint and bitmap regression tests.
        internal static void DrawCollapsedCombo(Graphics g, Rectangle bounds, Rectangle button, Rectangle item,
            ThemePalette p, Font font, string text, bool enabled, bool pressed, bool rtl, bool focusCue)
        {
            using (var fill = new SolidBrush(p.Input)) g.FillRectangle(fill, bounds);
            Rectangle inner = Rectangle.Inflate(bounds, -1, -1);
            if (inner.Width <= 0 || inner.Height <= 0) return;
            Rectangle paintButton = Rectangle.Intersect(inner, GetComboButtonPaintBounds(button, g.DpiX, rtl));
            Rectangle textArea = inner;
            if (!paintButton.IsEmpty)
                textArea = rtl ? Rectangle.FromLTRB(paintButton.Right, inner.Top, inner.Right, inner.Bottom)
                    : Rectangle.FromLTRB(inner.Left, inner.Top, paintButton.Left, inner.Bottom);
            if (item.Width > 0 && item.Height > 0) textArea = Rectangle.Intersect(textArea, item);
            if (textArea.Width > 0 && textArea.Height > 0)
            {
                Color back = p.Input;
                Color fore = enabled ? p.Text : p.Muted;
                using (var fill = new SolidBrush(back)) g.FillRectangle(fill, textArea);
                TextRenderer.DrawText(g, text ?? string.Empty, font, textArea, fore,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis |
                    TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping |
                    (rtl ? TextFormatFlags.RightToLeft | TextFormatFlags.Right : TextFormatFlags.Left));
                if (enabled && focusCue) ControlPaint.DrawFocusRectangle(g, textArea, fore, back);
            }
            DrawComboButton(g, bounds, paintButton, p, enabled, pressed, rtl, button);
            DrawComboOutline(g, bounds, p.Border);
        }

        // WM_PRINTCLIENT asks the original WinForms/native control to render into a supplied DC. 
		// Forward directly to the previous window procedure, not SendMessage(Handle, ...), which would re-enter this hook. 
		// The PRF_CLIENT flag is also required by the WinForms Flat/Popup ComboBox print path.
        private void PaintLightComboToDC(IntPtr dc, Rectangle bounds, ThemePalette p)
        {
            using (var target = Graphics.FromHdc(dc))
            using (var buffer = BufferedGraphicsManager.Current.Allocate(target, bounds))
            {
                Graphics g = buffer.Graphics;
                // Initialize even the small corner pixels outside the native rounded frame.
                g.Clear(control.Parent != null ? control.Parent.BackColor : SystemColors.Control);
                IntPtr printDC = g.GetHdc();
                try
                {
                    const int WM_PRINTCLIENT = 0x0318;
                    const int PRF_CLIENT = 0x0004;
                    const int PRF_ERASEBKGND = 0x0008;
                    var print = Message.Create(Handle, WM_PRINTCLIENT, printDC,
                        new IntPtr(PRF_CLIENT | PRF_ERASEBKGND));
                    base.WndProc(ref print);
                }
                finally { g.ReleaseHdc(printDC); }

                // Keep the accepted Light arrow appearance, but never overlay it directly on a visible window or in a mouse message.
                Rectangle button;
                bool pressed;
                if (TryGetComboButton(Handle, out button, out pressed))
                {
                    bool rtl = control.RightToLeft == RightToLeft.Yes;
                    bool hot = combo.Visible && button.Contains(combo.PointToClient(Control.MousePosition));
                    DrawComboButton(g, bounds, button, p, combo.Enabled, pressed, rtl, button, hot);
                }
                buffer.Render(target);
            }
        }

        internal static bool TryGetComboButton(IntPtr handle, out Rectangle button, out bool pressed)
        {
            var info = new ComboInfo { Size = Marshal.SizeOf(typeof(ComboInfo)) };
            bool found = GetComboBoxInfo(handle, ref info);
            button = found ? Rectangle.FromLTRB(info.Button.Left, info.Button.Top, info.Button.Right, info.Button.Bottom) : Rectangle.Empty;
            pressed = found && (info.ButtonState & 8) != 0;
            return found && button.Width > 0 && button.Height > 0;
        }

        internal static Rectangle GetComboButtonPaintBounds(Rectangle button, float dpiX, bool rtl)
        {
            if (button.Width <= 0 || button.Height <= 0) return Rectangle.Empty;
            int seam = Math.Max(2, (int)Math.Ceiling(2f * dpiX / 96f));
            return rtl
                ? Rectangle.FromLTRB(button.Left, button.Top, button.Right + seam, button.Bottom)
                : Rectangle.FromLTRB(button.Left - seam, button.Top, button.Right, button.Bottom);
        }

        internal static void DrawComboButton(Graphics graphics, Rectangle bounds, Rectangle button,
            ThemePalette p, bool enabled, bool pressed, bool rtl, Rectangle? glyphBounds = null, bool hot = false)
        {
            Rectangle inner = Rectangle.Inflate(bounds, -1, -1);
            button = Rectangle.Intersect(inner, button);
            if (button.Width < 3 || button.Height < 3) return;
            bool light = ReferenceEquals(p, ThemePalette.LightChoices);
            bool down = enabled && pressed;
            Color surface = light
                ? (enabled ? (hot ? p.Button : p.Input) : SystemColors.Control)
                : (enabled ? p.Button : p.Input);
            using (var fill = new SolidBrush(down ? p.Selection : surface))
                graphics.FillRectangle(fill, button);
            if (!light)
            {
                int divider = rtl ? button.Right - 1 : button.Left;
                using (var pen = new Pen(p.Border)) graphics.DrawLine(pen, divider, button.Top, divider, button.Bottom - 1);
            }
            var glyph = Rectangle.Intersect(button, glyphBounds ?? button);
            ThemeArrowPainter.DrawChevron(graphics, glyph, ThemeArrowPainter.GlyphColor(p, enabled, down));
        }

        internal static void DrawComboOutline(Graphics graphics, Rectangle bounds, Color border)
        {
            if (bounds.Width < 2 || bounds.Height < 2) return;
            using (var pen = new Pen(border))
                graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
        private void PaintBorder(Color color)
        {
            int style = GetWindowLong(Handle, -16), extended = GetWindowLong(Handle, -20);
            if ((style & 0x00800000) == 0 && (extended & 0x00000200) == 0) return; // WS_BORDER / WS_EX_CLIENTEDGE
            NativeRect window, client;
            var origin = new Point();
            if (!GetWindowRect(Handle, out window) || !GetClientRect(Handle, out client) || !ClientToScreen(Handle, ref origin)) return;
            int width = window.Right - window.Left, height = window.Bottom - window.Top;
            int left = origin.X - window.Left, top = origin.Y - window.Top;
            // The opposite inset can include a scrollbar. Use the smaller edge on each axis to leave any scrollbar and its corner untouched.
            int x = Math.Min(left, width - left - (client.Right - client.Left));
            int y = Math.Min(top, height - top - (client.Bottom - client.Top));
            if (x <= 0 || y <= 0 || width <= x * 2 || height <= y * 2) return;
            IntPtr dc = GetWindowDC(Handle);
            if (dc == IntPtr.Zero) return;
            try
            {
                using (var g = Graphics.FromHdc(dc))
                using (var brush = new SolidBrush(color))
                {
                    g.FillRectangle(brush, 0, 0, width, y);
                    g.FillRectangle(brush, 0, height - y, width, y);
                    g.FillRectangle(brush, 0, y, x, height - y * 2);
                    g.FillRectangle(brush, width - x, y, x, height - y * 2);
                }
            }
            finally { ReleaseDC(Handle, dc); }
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct PaintStruct
        {
            public IntPtr DC;
            public int Erase;
            public NativeRect Paint;
            public int Restore, IncUpdate;
            public int Reserved0, Reserved1, Reserved2, Reserved3, Reserved4, Reserved5, Reserved6, Reserved7;
        }
        [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintStruct paint);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EndPaint(IntPtr hwnd, ref PaintStruct paint);
        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);
        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)]
        private struct ComboInfo
        {
            public int Size;
            public NativeRect Item, Button;
            public int ButtonState;
            public IntPtr Combo, Edit, List;
        }
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboInfo info);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("user32.dll")] private static extern bool GetClientRect(IntPtr hwnd, out NativeRect rect);
        [DllImport("user32.dll")] private static extern bool ClientToScreen(IntPtr hwnd, ref Point point);
        [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr hwnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("user32.dll")] private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);
    }
}
