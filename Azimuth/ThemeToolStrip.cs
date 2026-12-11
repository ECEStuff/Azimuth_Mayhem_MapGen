using System.Windows.Forms;

namespace Azimuth
{
    // Keep normal WinForms overflow, item ownership, and keyboard handling.
    internal sealed class ThemeToolStrip : ToolStrip
    {
        private readonly ThemeStripOverflow overflow;

        public ThemeToolStrip()
        {
            var button = OverflowButton;
            var original = button.DropDown;
            overflow = new ThemeStripOverflow(button);
            button.DropDown = overflow;
            original.Dispose();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Explicitly initialize the dark toolbar's paint surface, even during its first display or resize. Leave Light and High Contrast on the normal path.
            if (Renderer is ThemeStripRenderer renderer && renderer.UsesOpaqueToolbarBackground && BackgroundImage == null)
            {
                renderer.DrawToolStripBackground(new ToolStripRenderEventArgs(e.Graphics,
                    this, ClientRectangle, BackColor));
                return;
            }
            base.OnPaintBackground(e);
        }

        protected override void SetDisplayedItems()
        {
            base.SetDisplayedItems();
            // Base construction can perform layout before the popup exists.
            // The parent has populated its overflow collection at this point, but has not yet resumed the popup's layout.
            if (overflow != null && !overflow.IsDisposed)
                overflow.RemoveDuplicateEntries();
        }

        protected override void Dispose(bool disposing)
        {
            try { base.Dispose(disposing); }
            finally
            {
                // The framework first tears down the owning strip and its items.
                if (disposing && overflow != null && !overflow.IsDisposed)
                    overflow.Dispose();
            }
        }
    }
}
