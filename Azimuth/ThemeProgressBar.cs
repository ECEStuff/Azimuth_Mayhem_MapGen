using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    // Indeterminate activity only: never implies a measurable generation percentage.
    [ToolboxItem(false)]
    public sealed class ThemeProgressBar : Control
    {
        private readonly Timer animation;
        private readonly Stopwatch clock = new Stopwatch();
        private readonly ProgressBar native;
        private ThemePalette activePalette;

        public ThemeProgressBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            SetStyle(ControlStyles.Selectable, false);
            TabStop = false;
            AccessibleRole = AccessibleRole.ProgressBar;
            Size = new Size(100, 23);
            native = new ProgressBar { Dock = DockStyle.Fill, Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 0, Visible = false, TabStop = false };
            Controls.Add(native);
            animation = new Timer { Interval = 30 };
            animation.Tick += (s, e) => Invalidate();
            UpdateAnimation();
        }

        internal ThemePalette ActivePalette
        {
            get => activePalette;
            set { activePalette = value; UpdateAnimation(); Invalidate(); }
        }

        internal bool UsesNativeRendering => SystemInformation.HighContrast ||
            (activePalette != null && activePalette.HighContrast);

        private void UpdateAnimation()
        {
            if (animation == null || native == null || IsDisposed || Disposing) return;
            bool system = UsesNativeRendering;
            bool running = IsHandleCreated && Visible && !DesignMode &&
                LicenseManager.UsageMode != LicenseUsageMode.Designtime;
            native.MarqueeAnimationSpeed = system && running ? 30 : 0;
            native.Visible = system;
            if (running && !system)
            {
                if (!animation.Enabled) { clock.Restart(); animation.Start(); }
            }
            else { animation.Stop(); clock.Reset(); }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateAnimation();
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (animation != null) animation.Stop();
            if (clock != null) clock.Reset();
            base.OnHandleDestroyed(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateAnimation();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!UsesNativeRendering)
                DrawFrame(e.Graphics, ClientRectangle, activePalette, (clock.ElapsedMilliseconds % 1600) / 1600f);
        }

        internal static void DrawFrame(Graphics graphics, Rectangle bounds, ThemePalette palette, float phase)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0) return;
            Color track = palette == null ? Color.FromArgb(221, 221, 221) : palette.Input;
            Color border = palette == null ? Color.FromArgb(181, 181, 181) : palette.Border;
            Color accent = palette == null ? ThemePalette.LightAccent : palette.Selection;
            using (var fill = new SolidBrush(track)) graphics.FillRectangle(fill, bounds);
            using (var pen = new Pen(border)) graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            var inner = Rectangle.Inflate(bounds, -1, -1);
            if (inner.Width <= 0 || inner.Height <= 0) return;
            int segment = Math.Max(1, inner.Width / 5);
            float position = Math.Max(0f, Math.Min(1f, phase));
            int x = inner.Left - segment + (int)Math.Round((inner.Width + segment) * position);
            var visible = Rectangle.Intersect(inner, new Rectangle(x, inner.Top, segment, inner.Height));
            if (visible.Width > 0)
                using (var fill = new SolidBrush(accent)) graphics.FillRectangle(fill, visible);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animation != null) animation.Stop();
            try { base.Dispose(disposing); }
            finally { if (disposing && animation != null) animation.Dispose(); }
        }
    }
}
