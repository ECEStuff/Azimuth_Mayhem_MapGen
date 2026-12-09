
namespace Azimuth
{
    partial class WeaponsEditor
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(WeaponsEditor));
            this.gbAction = new Azimuth.ThemeGroupBox();
            this.rbAllShipStatsForRace = new Azimuth.ThemeRadioButton();
            this.rbAllShipStats = new Azimuth.ThemeRadioButton();
            this.rbRandomizeAllWeapons = new Azimuth.ThemeRadioButton();
            this.btnDoIt = new System.Windows.Forms.Button();
            this.btnExit = new System.Windows.Forms.Button();
            this.cbRace = new Azimuth.ThemeComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.btnRestore = new System.Windows.Forms.Button();
            this.lblNote = new System.Windows.Forms.Label();
            this.btnHelpMain = new System.Windows.Forms.Button();
            this.groupBox1 = new Azimuth.ThemeGroupBox();
            this.rbThirtypercent = new Azimuth.ThemeRadioButton();
            this.rbTwentypercent = new Azimuth.ThemeRadioButton();
            this.gbAction.SuspendLayout();
            this.groupBox1.SuspendLayout();
            this.SuspendLayout();
            // 
            // gbAction
            // 
            this.gbAction.Controls.Add(this.rbAllShipStatsForRace);
            this.gbAction.Controls.Add(this.rbAllShipStats);
            this.gbAction.Controls.Add(this.rbRandomizeAllWeapons);
            this.gbAction.Location = new System.Drawing.Point(20, 21);
            this.gbAction.Name = "gbAction";
            this.gbAction.Size = new System.Drawing.Size(304, 118);
            this.gbAction.TabIndex = 0;
            this.gbAction.TabStop = false;
            this.gbAction.Text = "Action";
            // 
            // rbAllShipStatsForRace
            // 
            this.rbAllShipStatsForRace.AutoSize = true;
            this.rbAllShipStatsForRace.Location = new System.Drawing.Point(14, 82);
            this.rbAllShipStatsForRace.Name = "rbAllShipStatsForRace";
            this.rbAllShipStatsForRace.Size = new System.Drawing.Size(172, 17);
            this.rbAllShipStatsForRace.TabIndex = 2;
            this.rbAllShipStatsForRace.Text = "Randomize selected race ships";
            this.rbAllShipStatsForRace.UseVisualStyleBackColor = true;
            this.rbAllShipStatsForRace.CheckedChanged += new System.EventHandler(this.Action_CheckedChanged);
            // 
            // rbAllShipStats
            // 
            this.rbAllShipStats.AutoSize = true;
            this.rbAllShipStats.Location = new System.Drawing.Point(14, 54);
            this.rbAllShipStats.Name = "rbAllShipStats";
            this.rbAllShipStats.Size = new System.Drawing.Size(150, 17);
            this.rbAllShipStats.TabIndex = 1;
            this.rbAllShipStats.Text = "Randomize all races: ships";
            this.rbAllShipStats.UseVisualStyleBackColor = true;
            this.rbAllShipStats.CheckedChanged += new System.EventHandler(this.Action_CheckedChanged);
            // 
            // rbRandomizeAllWeapons
            // 
            this.rbRandomizeAllWeapons.AutoSize = true;
            this.rbRandomizeAllWeapons.Checked = true;
            this.rbRandomizeAllWeapons.Location = new System.Drawing.Point(14, 26);
            this.rbRandomizeAllWeapons.Name = "rbRandomizeAllWeapons";
            this.rbRandomizeAllWeapons.Size = new System.Drawing.Size(154, 17);
            this.rbRandomizeAllWeapons.TabIndex = 0;
            this.rbRandomizeAllWeapons.TabStop = true;
            this.rbRandomizeAllWeapons.Text = "Randomize weapon groups";
            this.rbRandomizeAllWeapons.UseVisualStyleBackColor = true;
            this.rbRandomizeAllWeapons.CheckedChanged += new System.EventHandler(this.Action_CheckedChanged);
            // 
            // btnDoIt
            // 
            this.btnDoIt.Location = new System.Drawing.Point(340, 23);
            this.btnDoIt.Name = "btnDoIt";
            this.btnDoIt.Size = new System.Drawing.Size(189, 23);
            this.btnDoIt.TabIndex = 1;
            this.btnDoIt.Text = "Execute";
            this.btnDoIt.UseVisualStyleBackColor = true;
            this.btnDoIt.Click += new System.EventHandler(this.btnDoIt_Click);
            // 
            // btnExit
            // 
            this.btnExit.Location = new System.Drawing.Point(449, 190);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(101, 23);
            this.btnExit.TabIndex = 2;
            this.btnExit.Text = "Exit";
            this.btnExit.UseVisualStyleBackColor = true;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // cbRace
            // 
            this.cbRace.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cbRace.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbRace.FormattingEnabled = true;
            this.cbRace.Location = new System.Drawing.Point(70, 151);
            this.cbRace.Name = "cbRace";
            this.cbRace.Size = new System.Drawing.Size(162, 21);
            this.cbRace.TabIndex = 3;
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.BackColor = System.Drawing.Color.Transparent;
            this.label1.Location = new System.Drawing.Point(20, 154);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(33, 13);
            this.label1.TabIndex = 4;
            this.label1.Text = "Race";
            // 
            // btnRestore
            // 
            this.btnRestore.Location = new System.Drawing.Point(340, 55);
            this.btnRestore.Name = "btnRestore";
            this.btnRestore.Size = new System.Drawing.Size(189, 23);
            this.btnRestore.TabIndex = 5;
            this.btnRestore.Text = "Restore Defaults";
            this.btnRestore.UseVisualStyleBackColor = true;
            this.btnRestore.Click += new System.EventHandler(this.btnRestore_Click);
            // 
            // lblNote
            // 
            this.lblNote.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.lblNote.Location = new System.Drawing.Point(20, 235);
            this.lblNote.Name = "lblNote";
            this.lblNote.Size = new System.Drawing.Size(530, 140);
            this.lblNote.TabIndex = 6;
            this.lblNote.Text = "One attribute profile per race. Production values follow the combined ship modifi" +
    "ers.";
            // 
            // btnHelpMain
            // 
            this.btnHelpMain.BackColor = System.Drawing.Color.LightGray;
            this.btnHelpMain.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(204)));
            this.btnHelpMain.ForeColor = System.Drawing.SystemColors.ControlText;
            this.btnHelpMain.Location = new System.Drawing.Point(330, 190);
            this.btnHelpMain.Name = "btnHelpMain";
            this.btnHelpMain.Size = new System.Drawing.Size(113, 25);
            this.btnHelpMain.TabIndex = 94;
            this.btnHelpMain.Text = "User Guide";
            this.btnHelpMain.UseVisualStyleBackColor = false;
            this.btnHelpMain.Click += new System.EventHandler(this.btnHelpMain_Click);
            // 
            // groupBox1
            // 
            this.groupBox1.Controls.Add(this.rbThirtypercent);
            this.groupBox1.Controls.Add(this.rbTwentypercent);
            this.groupBox1.Location = new System.Drawing.Point(330, 96);
            this.groupBox1.Name = "groupBox1";
            this.groupBox1.Size = new System.Drawing.Size(220, 73);
            this.groupBox1.TabIndex = 95;
            this.groupBox1.TabStop = false;
            this.groupBox1.Text = "Maximum adjustment";
            // 
            // rbThirtypercent
            // 
            this.rbThirtypercent.AutoSize = true;
            this.rbThirtypercent.Location = new System.Drawing.Point(7, 43);
            this.rbThirtypercent.Name = "rbThirtypercent";
            this.rbThirtypercent.Size = new System.Drawing.Size(51, 17);
            this.rbThirtypercent.TabIndex = 1;
            this.rbThirtypercent.Text = "±15%";
            this.rbThirtypercent.UseVisualStyleBackColor = true;
            // 
            // rbTwentypercent
            // 
            this.rbTwentypercent.AutoSize = true;
            this.rbTwentypercent.Checked = true;
            this.rbTwentypercent.Location = new System.Drawing.Point(7, 20);
            this.rbTwentypercent.Name = "rbTwentypercent";
            this.rbTwentypercent.Size = new System.Drawing.Size(51, 17);
            this.rbTwentypercent.TabIndex = 0;
            this.rbTwentypercent.TabStop = true;
            this.rbTwentypercent.Text = "±10%";
            this.rbTwentypercent.UseVisualStyleBackColor = true;
            // 
            // WeaponsEditor
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(569, 390);
            this.Controls.Add(this.groupBox1);
            this.Controls.Add(this.btnHelpMain);
            this.Controls.Add(this.lblNote);
            this.Controls.Add(this.btnRestore);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.cbRace);
            this.Controls.Add(this.btnExit);
            this.Controls.Add(this.btnDoIt);
            this.Controls.Add(this.gbAction);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "WeaponsEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Ship and Weapon Stats Editor";
            this.Load += new System.EventHandler(this.WeaponsEditor_Load);
            this.gbAction.ResumeLayout(false);
            this.gbAction.PerformLayout();
            this.groupBox1.ResumeLayout(false);
            this.groupBox1.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Azimuth.ThemeGroupBox gbAction;
        private Azimuth.ThemeRadioButton rbAllShipStatsForRace;
        private Azimuth.ThemeRadioButton rbAllShipStats;
        private Azimuth.ThemeRadioButton rbRandomizeAllWeapons;
        private System.Windows.Forms.Button btnDoIt;
        private System.Windows.Forms.Button btnExit;
        private Azimuth.ThemeComboBox cbRace;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Button btnRestore;
        private System.Windows.Forms.Label lblNote;
        private System.Windows.Forms.Button btnHelpMain;
        private Azimuth.ThemeGroupBox groupBox1;
        private Azimuth.ThemeRadioButton rbThirtypercent;
        private Azimuth.ThemeRadioButton rbTwentypercent;
    }
}