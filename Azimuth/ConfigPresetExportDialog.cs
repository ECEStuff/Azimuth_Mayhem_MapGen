using System.Windows.Forms;

namespace Azimuth
{
    internal sealed partial class ConfigPresetExportDialog : Form
    {
        public ConfigPresetExportDialog()
        {
            InitializeComponent();
            ThemeManager.Attach(this);
        }

        internal bool ExportBothPages => bothPages.Enabled && bothPages.Checked;
        internal bool CustomizedOnly => customizedSettings.Checked;

        internal DialogResult ShowOptions(IWin32Window owner, bool canExportBothPages, string currentPageId)
        {
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("ConfigPresetExportDialog.Caption");
            currentPage.Text = X3Utils.Ui("ConfigPresetExportDialog.CurrentPageFormat", currentPageId);
            bothPages.Enabled = canExportBothPages;
            bothPages.Checked = canExportBothPages;
            currentPage.Checked = !canExportBothPages;
            allSettings.Checked = true;
            DialogResult = DialogResult.None;
            return ShowDialog(owner);
        }
    }
}
