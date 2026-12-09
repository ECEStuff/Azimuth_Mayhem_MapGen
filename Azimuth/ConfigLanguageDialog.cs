using System;
using System.Windows.Forms;

namespace Azimuth
{
    internal sealed partial class ConfigLanguageDialog : Form
    {
        public ConfigLanguageDialog() { InitializeComponent(); ThemeManager.Attach(this); }

        internal string SelectedLanguage => (string)languageList.SelectedItem;

        internal DialogResult ShowOptions(IWin32Window owner, string[] codes, string preferred)
        {
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("ConfigLanguageDialog.Caption");
            languageList.Items.Clear();
            languageList.Items.AddRange(codes);
            int index = Array.IndexOf(codes, ConfigResourceLanguages.Normalize(preferred));
            languageList.SelectedIndex = index;
            openButton.Enabled = index >= 0;
            languageList.SelectedIndexChanged += (s, e) => openButton.Enabled = languageList.SelectedIndex >= 0;
            return ShowDialog(owner);
        }
    }
}
