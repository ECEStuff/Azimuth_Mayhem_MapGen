using System.Windows.Forms;

namespace Azimuth
{
    internal sealed partial class ConfigPresetImportDialog : Form
    {
        public ConfigPresetImportDialog()
        {
            InitializeComponent();
            ThemeManager.Attach(this);
        }

        internal bool ResetBeforeImport => resetMode.Checked;

        internal DialogResult ShowOptions(IWin32Window owner)
        {
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("ConfigPresetImportDialog.Caption");
            mergeMode.Checked = true;
            DialogResult = DialogResult.None;
            return ShowDialog(owner);
        }
    }
}
