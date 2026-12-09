namespace Azimuth
{
    partial class ConfigLanguageDialog
    {
        private System.Windows.Forms.Label explanation;
        private Azimuth.ThemeComboBox languageList;
        private System.Windows.Forms.Button openButton;
        private System.Windows.Forms.Button cancelButton;

        private void InitializeComponent()
        {
            this.explanation = new System.Windows.Forms.Label();
            this.languageList = new Azimuth.ThemeComboBox();
            this.openButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.SuspendLayout();
            this.explanation.Location = new System.Drawing.Point(12, 12);
            this.explanation.Name = "explanation";
            this.explanation.Size = new System.Drawing.Size(456, 56);
            this.explanation.Text = "Choose the installed game resource language (Lxxx). This does not change Azimuth's interface or game language.";
            this.languageList.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.languageList.Location = new System.Drawing.Point(12, 76);
            this.languageList.Name = "languageList";
            this.languageList.Size = new System.Drawing.Size(456, 21);
            this.languageList.TabIndex = 0;
            this.openButton.Location = new System.Drawing.Point(228, 112);
            this.openButton.Name = "openButton";
            this.openButton.Size = new System.Drawing.Size(116, 30);
            this.openButton.Text = "Open";
            this.openButton.TabIndex = 1;
            this.openButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.cancelButton.Location = new System.Drawing.Point(352, 112);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(116, 30);
            this.cancelButton.Text = "Cancel";
            this.cancelButton.TabIndex = 2;
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.AcceptButton = this.openButton;
            this.CancelButton = this.cancelButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(480, 154);
            this.Controls.Add(this.explanation);
            this.Controls.Add(this.languageList);
            this.Controls.Add(this.openButton);
            this.Controls.Add(this.cancelButton);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ConfigLanguageDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Configuration resource language";
            this.ResumeLayout(false);
        }
    }
}
