using System;
using System.Windows.Forms;

namespace Azimuth
{
    internal sealed partial class AboutDialog : Form
    {
        public AboutDialog()
        {
            InitializeComponent();
            ThemeManager.Attach(this);
            Text = X3Utils.Ui("btnAbout");
            aboutText.Text = X3Utils.Ui("About.Body", X3Utils.GetVersion())
                .Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
            okButton.Text = X3Utils.Ui("btnOk");
            ActiveControl = okButton;
        }
    }
}
