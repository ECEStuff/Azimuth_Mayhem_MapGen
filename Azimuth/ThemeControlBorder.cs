using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Native edit/list/panel borders are non-client pixels.
	// Repaint only those pixels; never the edit surface, scrollbars, selection or input behavior.
    internal sealed class ThemeControlBorder : NativeWindow, IDisposable
    {
        private readonly Control control;
        private readonly Color color;
        private readonly ComboBox combo;
        private readonly ThemePalette palette;
        internal ThemeControlBorder(Control control, ThemePalette palette)
        {
            this.control = control;
            this.palette = palette;
            this.color = palette.Border;
            combo = control as ComboBox;
            control.HandleCreated += OnHandleCreated;
            control.HandleDestroyed += OnHandleDestroyed;
            if (control.IsHandleCreated) Attach();
        }

        private void OnHandleCreated(object sender, EventArgs e) { Attach(); }
        private void OnHandleDestroyed(object sender, EventArgs e)
        {
            if (Handle != IntPtr.Zero) ReleaseHandle();
        }
        private void Attach()
        {
            if (Handle != IntPtr.Zero) ReleaseHandle();
            AssignHandle(control.Handle);
            InvalidateFrame();
            if (combo != null) control.Invalidate();
        }
        private void InvalidateFrame()
        {
            if (control.IsHandleCreated && !control.IsDisposed)
                RedrawWindow(control.Handle, IntPtr.Zero, IntPtr.Zero, 0x0401); // FRAME | INVALIDATE
        }
        public void Dispose()
        {
            control.HandleCreated -= OnHandleCreated;
            control.HandleDestroyed -= OnHandleDestroyed;
            if (Handle != IntPtr.Zero) ReleaseHandle();
            InvalidateFrame();
            if (combo != null && !control.IsDisposed) control.Invalidate();
        }
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if ((m.Msg == 0x0085 || m.Msg == 0x0086 || m.Msg == 0x000F) && Handle != IntPtr.Zero)
                PaintBorder();
            if (combo == null || combo.DropDownStyle != ComboBoxStyle.DropDownList || Handle == IntPtr.Zero) return;
            // Both hosted and standalone ComboBoxes have a separate native arrow-button surface and separator, in addition to the outer border.
            switch (m.Msg)
            {
                case 0x000F: // WM_PAINT
                    if (m.WParam != IntPtr.Zero)
                    {
                        using (var graphics = Graphics.FromHdc(m.WParam))
                            PaintComboFace(graphics);
                        break;
                    }
                    goto case 0x0200;
                case 0x0085: // WM_NCPAINT
                case 0x0086: // WM_NCACTIVATE
                case 0x0100: // WM_KEYDOWN
                case 0x0101: // WM_KEYUP
                case 0x0200: // WM_MOUSEMOVE
                case 0x02A1: // WM_MOUSEHOVER
                case 0x02A3: // WM_MOUSELEAVE
                case 0x0007: // WM_SETFOCUS
                case 0x0008: // WM_KILLFOCUS
                case 0x000A: // WM_ENABLE
                case 0x0201: // WM_LBUTTONDOWN
                case 0x0202: // WM_LBUTTONUP
                case 0x014F: // CB_SHOWDROPDOWN
                    if (control.Visible)
                        using (var graphics = Graphics.FromHwnd(Handle))
                            PaintComboFace(graphics);
                    break;
                case 0x0318: // WM_PRINTCLIENT
                    if (m.WParam != IntPtr.Zero)
                        using (var graphics = Graphics.FromHdc(m.WParam))
                            PaintComboFace(graphics);
                    break;
            }
        }

        private void PaintComboFace(Graphics graphics)
        {
            Rectangle bounds = control.ClientRectangle;
            var info = new ComboInfo { Size = Marshal.SizeOf(typeof(ComboInfo)) };
            if (GetComboBoxInfo(Handle, ref info))
            {
                bool rtl = control.RightToLeft == RightToLeft.Yes;
                var button = Rectangle.FromLTRB(info.Button.Left, info.Button.Top, info.Button.Right, info.Button.Bottom);
                var item = Rectangle.FromLTRB(info.Item.Left, info.Item.Top, info.Item.Right, info.Item.Bottom);
                // Cover the flat renderer's divider immediately beside the native button, but never paint over the selected item's text area.
                int seam = Math.Max(1, (int)Math.Ceiling(graphics.DpiX / 96f));
                if (rtl) button = Rectangle.FromLTRB(button.Left, button.Top, Math.Max(button.Right, Math.Min(item.Left, button.Right + seam)), button.Bottom);
                else button = Rectangle.FromLTRB(Math.Min(button.Left, Math.Max(item.Right, button.Left - seam)), button.Top, button.Right, button.Bottom);
                DrawComboButton(graphics, bounds, button, palette, combo.Enabled, (info.ButtonState & 8) != 0, rtl);
            }
            DrawComboOutline(graphics, bounds, color);
        }

        internal static void DrawComboButton(Graphics graphics, Rectangle bounds, Rectangle button,
            ThemePalette p, bool enabled, bool pressed, bool rtl)
        {
            Rectangle inner = Rectangle.Inflate(bounds, -1, -1);
            button = Rectangle.Intersect(inner, button);
            if (button.Width < 3 || button.Height < 3) return;
            using (var fill = new SolidBrush(enabled && pressed ? p.Selection : enabled ? p.Button : p.Input))
                graphics.FillRectangle(fill, button);
            int divider = rtl ? button.Right - 1 : button.Left;
            using (var pen = new Pen(p.Border)) graphics.DrawLine(pen, divider, button.Top, divider, button.Bottom - 1);
            int x = button.Left + button.Width / 2, y = button.Top + button.Height / 2;
            int half = Math.Max(1, Math.Min(button.Width / 3, (int)Math.Round(4 * graphics.DpiX / 96f)));
            int drop = Math.Max(1, Math.Min(button.Height / 3, (int)Math.Round(2 * graphics.DpiY / 96f)));
            using (var arrow = new SolidBrush(enabled ? p.Text : p.Muted))
                graphics.FillPolygon(arrow, new[] { new Point(x - half, y - drop), new Point(x + half, y - drop), new Point(x, y + drop) });
        }

        internal static void DrawComboOutline(Graphics graphics, Rectangle bounds, Color border)
        {
            if (bounds.Width < 2 || bounds.Height < 2) return;
            using (var pen = new Pen(border))
                graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
        }
        private void PaintBorder()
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
