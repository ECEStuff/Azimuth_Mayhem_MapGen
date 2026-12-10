using System.Windows.Forms;

namespace Azimuth
{
    // The framework's split-stack layout can insert an overflow item twice when it enumerates both left- and right-aligned toolbar items.
    // Work only on the transient, non-owning display collection, not Items.
    internal sealed class ThemeStripOverflow : ToolStripOverflow
    {
        internal ThemeStripOverflow(ToolStripOverflowButton owner) : base(owner) { }

        internal void RemoveDuplicateEntries()
        {
            ToolStripItemCollection displayed = DisplayedItems;
            for (int i = displayed.Count - 1; i >= 0; i--)
            {
                if (displayed.IndexOf(displayed[i]) < i)
                    displayed.RemoveAt(i);
            }
        }

        internal int DisplayedItemCount => DisplayedItems.Count;
    }
}
