using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    partial class ConfigPresetExportDialog
    {
        private ThemeGroupBox scopeGroup;
        private Azimuth.ThemeRadioButton bothPages;
        private Azimuth.ThemeRadioButton currentPage;
        private ThemeGroupBox contentsGroup;
        private Azimuth.ThemeRadioButton allSettings;
        private Azimuth.ThemeRadioButton customizedSettings;
        private Button exportButton;
        private Button cancelButton;

        private void InitializeComponent()
        {
            this.scopeGroup = new Azimuth.ThemeGroupBox();
            this.bothPages = new Azimuth.ThemeRadioButton();
            this.currentPage = new Azimuth.ThemeRadioButton();
            this.contentsGroup = new Azimuth.ThemeGroupBox();
            this.allSettings = new Azimuth.ThemeRadioButton();
            this.customizedSettings = new Azimuth.ThemeRadioButton();
            this.exportButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.scopeGroup.SuspendLayout();
            this.contentsGroup.SuspendLayout();
            this.SuspendLayout();
            // 
            // scopeGroup
            // 
            this.scopeGroup.Controls.Add(this.bothPages);
            this.scopeGroup.Controls.Add(this.currentPage);
            this.scopeGroup.Location = new System.Drawing.Point(12, 12);
            this.scopeGroup.Name = "scopeGroup";
            this.scopeGroup.Size = new System.Drawing.Size(536, 88);
            this.scopeGroup.TabIndex = 0;
            this.scopeGroup.Text = "Configuration pages";
            this.scopeGroup.TabStop = false;
            // 
            // bothPages
            // 
            this.bothPages.Location = new System.Drawing.Point(14, 23);
            this.bothPages.Name = "bothPages";
            this.bothPages.Size = new System.Drawing.Size(504, 22);
            this.bothPages.TabIndex = 1;
            this.bothPages.Text = "Both installed pages";
            this.bothPages.Checked = true;
            this.bothPages.UseVisualStyleBackColor = true;
            // 
            // currentPage
            // 
            this.currentPage.Location = new System.Drawing.Point(14, 51);
            this.currentPage.Name = "currentPage";
            this.currentPage.Size = new System.Drawing.Size(504, 22);
            this.currentPage.TabIndex = 2;
            this.currentPage.Text = "Current page only";
            this.currentPage.UseVisualStyleBackColor = true;
            // 
            // contentsGroup
            // 
            this.contentsGroup.Controls.Add(this.allSettings);
            this.contentsGroup.Controls.Add(this.customizedSettings);
            this.contentsGroup.Location = new System.Drawing.Point(12, 110);
            this.contentsGroup.Name = "contentsGroup";
            this.contentsGroup.Size = new System.Drawing.Size(536, 88);
            this.contentsGroup.TabIndex = 3;
            this.contentsGroup.Text = "Settings to include";
            this.contentsGroup.TabStop = false;
            // 
            // allSettings
            // 
            this.allSettings.Location = new System.Drawing.Point(14, 23);
            this.allSettings.Name = "allSettings";
            this.allSettings.Size = new System.Drawing.Size(504, 22);
            this.allSettings.TabIndex = 4;
            this.allSettings.Text = "All settings";
            this.allSettings.Checked = true;
            this.allSettings.UseVisualStyleBackColor = true;
            // 
            // customizedSettings
            // 
            this.customizedSettings.Location = new System.Drawing.Point(14, 51);
            this.customizedSettings.Name = "customizedSettings";
            this.customizedSettings.Size = new System.Drawing.Size(504, 22);
            this.customizedSettings.TabIndex = 5;
            this.customizedSettings.Text = "Customized settings only";
            this.customizedSettings.UseVisualStyleBackColor = true;
            // 
            // exportButton
            // 
            this.exportButton.Location = new System.Drawing.Point(316, 212);
            this.exportButton.Name = "exportButton";
            this.exportButton.Size = new System.Drawing.Size(112, 30);
            this.exportButton.TabIndex = 6;
            this.exportButton.Text = "Export…";
            this.exportButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.exportButton.UseVisualStyleBackColor = true;
            // 
            // cancelButton
            // 
            this.cancelButton.Location = new System.Drawing.Point(436, 212);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(112, 30);
            this.cancelButton.TabIndex = 7;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.UseVisualStyleBackColor = true;
            // 
            // ConfigPresetExportDialog
            // 
            this.AcceptButton = this.exportButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(560, 254);
            this.Controls.Add(this.scopeGroup);
            this.Controls.Add(this.contentsGroup);
            this.Controls.Add(this.exportButton);
            this.Controls.Add(this.cancelButton);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ConfigPresetExportDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Export configuration preset";
            this.scopeGroup.ResumeLayout(false);
            this.contentsGroup.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
