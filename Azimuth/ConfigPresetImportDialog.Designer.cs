using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    partial class ConfigPresetImportDialog
    {
        private Label editionWarning;
        private ThemeGroupBox modeGroup;
        private Azimuth.ThemeRadioButton mergeMode;
        private Label mergeDescription;
        private Azimuth.ThemeRadioButton resetMode;
        private Label resetDescription;
        private Button applyButton;
        private Button cancelButton;

        private void InitializeComponent()
        {
            this.editionWarning = new System.Windows.Forms.Label();
            this.modeGroup = new Azimuth.ThemeGroupBox();
            this.mergeMode = new Azimuth.ThemeRadioButton();
            this.mergeDescription = new System.Windows.Forms.Label();
            this.resetMode = new Azimuth.ThemeRadioButton();
            this.resetDescription = new System.Windows.Forms.Label();
            this.applyButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.modeGroup.SuspendLayout();
            this.SuspendLayout();
            // 
            // editionWarning
            // 
            this.editionWarning.Location = new System.Drawing.Point(12, 12);
            this.editionWarning.Name = "editionWarning";
            this.editionWarning.Size = new System.Drawing.Size(556, 38);
            this.editionWarning.TabIndex = 0;
            this.editionWarning.Text = "Confirm that this preset is suitable for your installed Mayhem edition.";
            // 
            // modeGroup
            // 
            this.modeGroup.Controls.Add(this.mergeMode);
            this.modeGroup.Controls.Add(this.mergeDescription);
            this.modeGroup.Controls.Add(this.resetMode);
            this.modeGroup.Controls.Add(this.resetDescription);
            this.modeGroup.Location = new System.Drawing.Point(12, 58);
            this.modeGroup.Name = "modeGroup";
            this.modeGroup.Size = new System.Drawing.Size(556, 184);
            this.modeGroup.TabIndex = 1;
            this.modeGroup.Text = "How should the preset be applied?";
            this.modeGroup.TabStop = false;
            // 
            // mergeMode
            // 
            this.mergeMode.Location = new System.Drawing.Point(14, 22);
            this.mergeMode.Name = "mergeMode";
            this.mergeMode.Size = new System.Drawing.Size(528, 22);
            this.mergeMode.TabIndex = 2;
            this.mergeMode.Text = "Merge";
            this.mergeMode.Checked = true;
            this.mergeMode.UseVisualStyleBackColor = true;
            // 
            // mergeDescription
            // 
            this.mergeDescription.Location = new System.Drawing.Point(34, 47);
            this.mergeDescription.Name = "mergeDescription";
            this.mergeDescription.Size = new System.Drawing.Size(508, 32);
            this.mergeDescription.TabIndex = 3;
            this.mergeDescription.Text = "Preserve settings not included in the preset.";
            // 
            // resetMode
            // 
            this.resetMode.Location = new System.Drawing.Point(14, 83);
            this.resetMode.Name = "resetMode";
            this.resetMode.Size = new System.Drawing.Size(528, 22);
            this.resetMode.TabIndex = 4;
            this.resetMode.Text = "Reset and apply";
            this.resetMode.UseVisualStyleBackColor = true;
            // 
            // resetDescription
            // 
            this.resetDescription.Location = new System.Drawing.Point(34, 108);
            this.resetDescription.Name = "resetDescription";
            this.resetDescription.Size = new System.Drawing.Size(508, 64);
            this.resetDescription.TabIndex = 5;
            this.resetDescription.Text = "Restore known defaults on matching preset pages, then apply the preset. Other pages and unknown defaults remain unchanged unless explicitly included.";
            // 
            // applyButton
            // 
            this.applyButton.Location = new System.Drawing.Point(336, 254);
            this.applyButton.Name = "applyButton";
            this.applyButton.Size = new System.Drawing.Size(112, 30);
            this.applyButton.TabIndex = 6;
            this.applyButton.Text = "Apply";
            this.applyButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.applyButton.UseVisualStyleBackColor = true;
            // 
            // cancelButton
            // 
            this.cancelButton.Location = new System.Drawing.Point(456, 254);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(112, 30);
            this.cancelButton.TabIndex = 7;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.UseVisualStyleBackColor = true;
            // 
            // ConfigPresetImportDialog
            // 
            this.AcceptButton = this.applyButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(580, 296);
            this.Controls.Add(this.editionWarning);
            this.Controls.Add(this.modeGroup);
            this.Controls.Add(this.applyButton);
            this.Controls.Add(this.cancelButton);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "ConfigPresetImportDialog";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Import configuration preset";
            this.modeGroup.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
