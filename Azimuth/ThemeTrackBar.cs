using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Azimuth
{
    // Paint only the current horizontal, tick-free sliders.
	// Native TrackBar retains the hit testing, range, keyboard/wheel support and notifications.
    [ToolboxItem(false)]
    public class ThemeTrackBar : TrackBar
    {
        internal ThemePalette ActivePalette { get; set; }
        private bool DrawDark => ActivePalette != null && !ActivePalette.HighContrast &&
            Orientation == Orientation.Horizontal && TickStyle == TickStyle.None;

        protected override void WndProc(ref Message m)
        {
            if (!DrawDark || !IsHandleCreated) { base.WndProc(ref m); return; }
            if (m.Msg == 0x0014) { m.Result = new IntPtr(1); return; } // WM_ERASEBKGND
            if (m.Msg == 0x000F) // WM_PAINT
            {
                if (m.WParam != IntPtr.Zero)
                {
                    using (var g = Graphics.FromHdc(m.WParam)) DrawSlider(g);
                }
                else
                {
                    PaintData data;
                    IntPtr dc = BeginPaint(Handle, out data);
                    if (dc == IntPtr.Zero) { base.WndProc(ref m); return; }
                    try { using (var g = Graphics.FromHdc(dc)) DrawSlider(g); }
                    finally { EndPaint(Handle, ref data); }
                }
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == 0x0318 && m.WParam != IntPtr.Zero) // WM_PRINTCLIENT
            {
                using (var g = Graphics.FromHdc(m.WParam)) DrawSlider(g);
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
            // Native thumb geometry changes during dragging, keyboard navigation, range changes, and programmatic TBM_SETPOS operations.
            switch (m.Msg)
            {
                case 0x0007: case 0x0008: case 0x000A: // focus / enabled
                case 0x0100: case 0x0101: // keys
                case 0x0201: case 0x0202: case 0x020A: // click / wheel
                case 0x0215: // capture changed
                case 0x0405: case 0x0406: case 0x0407: case 0x0408: // set position / range
                    Invalidate(); break;
                case 0x0200: // mouse move
                    if (Capture) Invalidate(); break;
            }
        }

        protected override void OnValueChanged(EventArgs e)
        {
            base.OnValueChanged(e);
            if (DrawDark) Invalidate();
        }

        private void DrawSlider(Graphics g)
        {
            NativeRect channel = new NativeRect(), thumb = new NativeRect();
            SendMessage(Handle, 0x0400 + 26, IntPtr.Zero, ref channel); // TBM_GETCHANNELRECT
            SendMessage(Handle, 0x0400 + 25, IntPtr.Zero, ref thumb); // TBM_GETTHUMBRECT
            DrawTrack(g, ClientRectangle, channel.Bounds, thumb.Bounds, ActivePalette, Enabled);
            if (Focused && ShowFocusCues && Enabled)
            {
                Rectangle focus = ClientRectangle;
                focus.Inflate(-1, -1);
                if (focus.Width > 0 && focus.Height > 0)
                    ControlPaint.DrawFocusRectangle(g, focus, ActivePalette.Text, ActivePalette.Panel);
            }
        }

        internal static void DrawTrack(Graphics g, Rectangle bounds, Rectangle channel, Rectangle thumb, ThemePalette p, bool enabled)
        {
            using (var background = new SolidBrush(p.Panel)) g.FillRectangle(background, bounds);
            if (channel.Width > 0 && channel.Height > 0)
            {
                int height = Math.Min(channel.Height, Math.Max(3, (int)Math.Round(4 * g.DpiY / 96f)));
                var track = new Rectangle(channel.X, channel.Y + (channel.Height - height) / 2, channel.Width, height);
                track = Rectangle.Intersect(track, bounds);
                using (var fill = new SolidBrush(enabled ? p.ControlOutline : p.Border)) g.FillRectangle(fill, track);
            }
            thumb = Rectangle.Intersect(thumb, bounds);
            if (thumb.Width < 2 || thumb.Height < 2) return;
            // Match the native horizontal thumb silhouette: straight shoulders and a downward point.
			// Keep the native thumb bounds for hit testing.
            int right = thumb.Right - 1, bottom = thumb.Bottom - 1;
            int tip = Math.Min(Math.Max(1, thumb.Height / 3), Math.Max(1, thumb.Width / 2));
            int shoulder = bottom - tip;
            var shape = new[] { new Point(thumb.Left, thumb.Top), new Point(right, thumb.Top),
                new Point(right, shoulder), new Point(thumb.Left + (thumb.Width - 1) / 2, bottom),
                new Point(thumb.Left, shoulder) };
            using (var fill = new SolidBrush(enabled ? p.Selection : p.Button)) g.FillPolygon(fill, shape);
            using (var pen = new Pen(enabled ? p.ControlOutline : p.Border)) g.DrawPolygon(pen, shape);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
            public Rectangle Bounds => Rectangle.FromLTRB(Left, Top, Right, Bottom);
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct PaintData
        {
            public IntPtr Hdc;
            public int Erase;
            public NativeRect PaintRect;
            public int Restore, IncUpdate;
            public int Reserved0, Reserved1, Reserved2, Reserved3, Reserved4, Reserved5, Reserved6, Reserved7;
        }
        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr wParam, ref NativeRect rect);
        [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintData data);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EndPaint(IntPtr hwnd, ref PaintData data);
    }
}
