using System.Drawing;
using System.Windows.Forms;

namespace Azimuth
{
    partial class GameConfigEditor
    {
        private ConfigSettingsGrid mayhemGrid;
        private ConfigSettingsGrid extensionsGrid;
        private ThemeTabControl pages;
        private TabPage mayhemPage;
        private TabPage extensionsPage;
        private ToolStrip bar;
        private Azimuth.ThemeToolStripComboBox sections;
        private ToolStripLabel filterLabel;
        private ToolStripTextBox search;
        private ToolStripButton customizedFilter;
        private ToolStripButton loadPreset;
        private ToolStripButton savePreset;
        private ToolStripButton restoreSelected;
        private ToolStripDropDownButton referenceButton;
        private ToolStripMenuItem chooseReference;
        private ToolStripMenuItem clearReference;
        private ToolStripButton restoreFile;
        private ToolStripButton saveClose;
        private ToolStripButton cancelClose;
        private Panel panel;
        private Label detailTitle;
        private Label detailMeta;
        private TextBox details;

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GameConfigEditor));
            this.mayhemGrid = new Azimuth.ConfigSettingsGrid();
            this.ID = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Value = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Section = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Title = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Default = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.Status = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extensionsGrid = new Azimuth.ConfigSettingsGrid();
            this.extID = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extValue = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extSection = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extTitle = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extDefault = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.extStatus = new System.Windows.Forms.DataGridViewTextBoxColumn();
            this.pages = new Azimuth.ThemeTabControl();
            this.mayhemPage = new System.Windows.Forms.TabPage();
            this.extensionsPage = new System.Windows.Forms.TabPage();
            this.bar = new System.Windows.Forms.ToolStrip();
            this.sections = new Azimuth.ThemeToolStripComboBox();
            this.filterLabel = new System.Windows.Forms.ToolStripLabel();
            this.search = new System.Windows.Forms.ToolStripTextBox();
            this.customizedFilter = new System.Windows.Forms.ToolStripButton();
            this.loadPreset = new System.Windows.Forms.ToolStripButton();
            this.savePreset = new System.Windows.Forms.ToolStripButton();
            this.restoreSelected = new System.Windows.Forms.ToolStripButton();
            this.referenceButton = new System.Windows.Forms.ToolStripDropDownButton();
            this.chooseReference = new System.Windows.Forms.ToolStripMenuItem();
            this.clearReference = new System.Windows.Forms.ToolStripMenuItem();
            this.restoreFile = new System.Windows.Forms.ToolStripButton();
            this.saveClose = new System.Windows.Forms.ToolStripButton();
            this.cancelClose = new System.Windows.Forms.ToolStripButton();
            this.panel = new System.Windows.Forms.Panel();
            this.details = new System.Windows.Forms.TextBox();
            this.detailMeta = new System.Windows.Forms.Label();
            this.detailTitle = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.mayhemGrid)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.extensionsGrid)).BeginInit();
            this.pages.SuspendLayout();
            this.mayhemPage.SuspendLayout();
            this.extensionsPage.SuspendLayout();
            this.bar.SuspendLayout();
            this.panel.SuspendLayout();
            this.SuspendLayout();
            // 
            // mayhemGrid
            // 
            this.mayhemGrid.AllowUserToAddRows = false;
            this.mayhemGrid.AllowUserToDeleteRows = false;
            this.mayhemGrid.AllowUserToResizeRows = false;
            this.mayhemGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.mayhemGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.Title,
            this.Value,
            this.Default,
            this.Section,
            this.Status,
            this.ID});
            this.mayhemGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.mayhemGrid.Location = new System.Drawing.Point(0, 0);
            this.mayhemGrid.MultiSelect = false;
            this.mayhemGrid.Name = "mayhemGrid";
            this.mayhemGrid.RowHeadersVisible = false;
            this.mayhemGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.mayhemGrid.Size = new System.Drawing.Size(1092, 439);
            this.mayhemGrid.TabIndex = 0;
            // 
            // ID
            // 
            this.ID.HeaderText = "ID";
            this.ID.Name = "ID";
            this.ID.ReadOnly = true;
            this.ID.Visible = false;
            this.ID.Width = 65;
            // 
            // Value
            // 
            this.Value.HeaderText = "Current";
            this.Value.Name = "Value";
            this.Value.MinimumWidth = 80;
            this.Value.Width = 80;
            // 
            // Section
            // 
            this.Section.HeaderText = "Section";
            this.Section.Name = "Section";
            this.Section.MinimumWidth = 135;
            this.Section.ReadOnly = true;
            this.Section.Width = 145;
            // 
            // Title
            // 
            this.Title.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.Title.HeaderText = "Setting";
            this.Title.Name = "Title";
            this.Title.MinimumWidth = 250;
            this.Title.ReadOnly = true;
            // 
            // Default
            // 
            this.Default.HeaderText = "Default";
            this.Default.Name = "Default";
            this.Default.MinimumWidth = 80;
            this.Default.ReadOnly = true;
            this.Default.Width = 80;
            // 
            // Status
            // 
            this.Status.HeaderText = "Status";
            this.Status.Name = "Status";
            this.Status.MinimumWidth = 150;
            this.Status.ReadOnly = true;
            this.Status.Width = 160;
            // 
            // extensionsGrid
            // 
            this.extensionsGrid.AllowUserToAddRows = false;
            this.extensionsGrid.AllowUserToDeleteRows = false;
            this.extensionsGrid.AllowUserToResizeRows = false;
            this.extensionsGrid.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this.extensionsGrid.Columns.AddRange(new System.Windows.Forms.DataGridViewColumn[] {
            this.extTitle,
            this.extValue,
            this.extDefault,
            this.extSection,
            this.extStatus,
            this.extID});
            this.extensionsGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this.extensionsGrid.Location = new System.Drawing.Point(0, 0);
            this.extensionsGrid.MultiSelect = false;
            this.extensionsGrid.Name = "extensionsGrid";
            this.extensionsGrid.RowHeadersVisible = false;
            this.extensionsGrid.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.extensionsGrid.Size = new System.Drawing.Size(1092, 439);
            this.extensionsGrid.TabIndex = 0;
            // 
            // extID
            // 
            this.extID.HeaderText = "ID";
            this.extID.Name = "extID";
            this.extID.ReadOnly = true;
            this.extID.Visible = false;
            this.extID.Width = 65;
            // 
            // extValue
            // 
            this.extValue.HeaderText = "Current";
            this.extValue.Name = "extValue";
            this.extValue.MinimumWidth = 80;
            this.extValue.Width = 80;
            // 
            // extSection
            // 
            this.extSection.HeaderText = "Section";
            this.extSection.Name = "extSection";
            this.extSection.MinimumWidth = 135;
            this.extSection.ReadOnly = true;
            this.extSection.Width = 145;
            // 
            // extTitle
            // 
            this.extTitle.AutoSizeMode = System.Windows.Forms.DataGridViewAutoSizeColumnMode.Fill;
            this.extTitle.HeaderText = "Setting";
            this.extTitle.Name = "extTitle";
            this.extTitle.MinimumWidth = 250;
            this.extTitle.ReadOnly = true;
            // 
            // extDefault
            // 
            this.extDefault.HeaderText = "Default";
            this.extDefault.Name = "extDefault";
            this.extDefault.MinimumWidth = 80;
            this.extDefault.ReadOnly = true;
            this.extDefault.Width = 80;
            // 
            // extStatus
            // 
            this.extStatus.HeaderText = "Status";
            this.extStatus.Name = "extStatus";
            this.extStatus.MinimumWidth = 150;
            this.extStatus.ReadOnly = true;
            this.extStatus.Width = 160;
            // 
            // pages
            this.pages.Controls.Add(this.mayhemPage);
            this.pages.Controls.Add(this.extensionsPage);
            this.pages.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pages.DrawMode = System.Windows.Forms.TabDrawMode.OwnerDrawFixed;
            this.pages.DrawItem += new System.Windows.Forms.DrawItemEventHandler(this.pages_DrawItem);
            this.pages.Location = new System.Drawing.Point(0, 25);
            this.pages.Name = "pages";
            this.pages.SelectedIndex = 0;
            this.pages.Size = new System.Drawing.Size(1100, 465);
            this.pages.TabIndex = 0;
            // mayhemPage
            this.mayhemPage.Controls.Add(this.mayhemGrid);
            this.mayhemPage.Name = "mayhemPage";
            this.mayhemPage.Text = "Mayhem (9972)";
            this.mayhemPage.UseVisualStyleBackColor = true;
            // extensionsPage
            this.extensionsPage.Controls.Add(this.extensionsGrid);
            this.extensionsPage.Name = "extensionsPage";
            this.extensionsPage.Text = "Extensions (9973)";
            this.extensionsPage.UseVisualStyleBackColor = true;
            // bar
            // 
            this.bar.CanOverflow = true;
            this.bar.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            this.bar.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.sections,
            this.filterLabel,
            this.search,
            this.customizedFilter,
            this.loadPreset,
            this.savePreset,
            this.restoreSelected,
            this.referenceButton,
            this.restoreFile,
            this.cancelClose,
            this.saveClose});
            this.bar.Location = new System.Drawing.Point(0, 0);
            this.bar.Name = "bar";
            this.bar.Size = new System.Drawing.Size(1100, 25);
            this.bar.TabIndex = 2;
            // 
            // sections
            // 
            this.sections.AutoSize = false;
            this.sections.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.sections.Items.AddRange(new object[] {
            "All sections"});
            this.sections.Name = "sections";
            this.sections.Size = new System.Drawing.Size(180, 21);
            this.sections.SelectedIndex = 0;
            // 
            // filterLabel
            // 
            this.filterLabel.Name = "filterLabel";
            this.filterLabel.Size = new System.Drawing.Size(33, 22);
            this.filterLabel.Text = "Filter";
            // 
            // search
            // 
            this.search.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.search.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.search.Name = "search";
            this.search.Size = new System.Drawing.Size(150, 25);
            // 
            // customizedFilter
            // 
            this.customizedFilter.CheckOnClick = true;
            this.customizedFilter.Name = "customizedFilter";
            this.customizedFilter.Size = new System.Drawing.Size(99, 22);
            this.customizedFilter.Text = "Customized only";
            // 
            // loadPreset
            // 
            this.loadPreset.Name = "loadPreset";
            this.loadPreset.Size = new System.Drawing.Size(72, 22);
            this.loadPreset.Text = "Load preset";
            // 
            // savePreset
            // 
            this.savePreset.Name = "savePreset";
            this.savePreset.Size = new System.Drawing.Size(70, 22);
            this.savePreset.Text = "Save preset";
            // 
            // restoreSelected
            // 
            this.restoreSelected.Name = "restoreSelected";
            this.restoreSelected.Size = new System.Drawing.Size(96, 22);
            this.restoreSelected.Text = "Reset selected";
            // 
            // referenceButton
            // 
            this.referenceButton.Name = "referenceButton";
            this.referenceButton.Size = new System.Drawing.Size(113, 22);
            this.referenceButton.Text = "Reference defaults…";
            this.referenceButton.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.chooseReference,
            this.clearReference});
            this.chooseReference.Name = "chooseReference";
            this.chooseReference.Text = "Choose reference…";
            this.clearReference.Name = "clearReference";
            this.clearReference.Text = "Forget reference";
            // 
            // restoreFile
            // 
            this.restoreFile.Name = "restoreFile";
            this.restoreFile.Size = new System.Drawing.Size(114, 22);
            this.restoreFile.Text = "Reset page to defaults";
            // 
            // saveClose
            // 
            this.saveClose.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.saveClose.Overflow = System.Windows.Forms.ToolStripItemOverflow.Never;
            this.saveClose.Name = "saveClose";
            this.saveClose.Size = new System.Drawing.Size(88, 22);
            this.saveClose.Text = "Save and close";
            // 
            // cancelClose
            // 
            this.cancelClose.Alignment = System.Windows.Forms.ToolStripItemAlignment.Right;
            this.cancelClose.Overflow = System.Windows.Forms.ToolStripItemOverflow.Never;
            this.cancelClose.Name = "cancelClose";
            this.cancelClose.Text = "Cancel";
            // 
            // panel
            // 
            this.panel.BackColor = System.Drawing.SystemColors.Window;
            this.panel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.panel.Controls.Add(this.details);
            this.panel.Controls.Add(this.detailMeta);
            this.panel.Controls.Add(this.detailTitle);
            this.panel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panel.Location = new System.Drawing.Point(0, 490);
            this.panel.Name = "panel";
            this.panel.Padding = new System.Windows.Forms.Padding(10, 8, 10, 8);
            this.panel.Size = new System.Drawing.Size(1100, 170);
            this.panel.TabIndex = 1;
            // 
            // details
            // 
            this.details.BackColor = System.Drawing.SystemColors.Window;
            this.details.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.details.Dock = System.Windows.Forms.DockStyle.Fill;
            this.details.Location = new System.Drawing.Point(10, 54);
            this.details.Multiline = true;
            this.details.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.details.Name = "details";
            this.details.ReadOnly = true;
            this.details.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.details.Size = new System.Drawing.Size(1078, 106);
            this.details.TabIndex = 0;
            this.details.Text = "Station attack behavior for ships without main batteries.";
            // 
            // detailMeta
            // 
            this.detailMeta.AutoEllipsis = true;
            this.detailMeta.Dock = System.Windows.Forms.DockStyle.Top;
            this.detailMeta.ForeColor = System.Drawing.SystemColors.GrayText;
            this.detailMeta.Location = new System.Drawing.Point(10, 32);
            this.detailMeta.Name = "detailMeta";
            this.detailMeta.Size = new System.Drawing.Size(1078, 22);
            this.detailMeta.TabIndex = 1;
            this.detailMeta.Text = "Combat  ·  9972 / 224";
            // 
            // detailTitle
            // 
            this.detailTitle.AutoEllipsis = true;
            this.detailTitle.Dock = System.Windows.Forms.DockStyle.Top;
            this.detailTitle.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold);
            this.detailTitle.Location = new System.Drawing.Point(10, 8);
            this.detailTitle.Name = "detailTitle";
            this.detailTitle.Size = new System.Drawing.Size(1078, 24);
            this.detailTitle.TabIndex = 2;
            this.detailTitle.Text = "Station attack behavior";
            // 
            // GameConfigEditor
            // 
            this.ClientSize = new System.Drawing.Size(1100, 660);
            this.Controls.Add(this.pages);
            this.Controls.Add(this.panel);
            this.Controls.Add(this.bar);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MinimumSize = new System.Drawing.Size(820, 460);
            this.Name = "GameConfigEditor";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Azimuth configuration";
            ((System.ComponentModel.ISupportInitialize)(this.mayhemGrid)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.extensionsGrid)).EndInit();
            this.mayhemPage.ResumeLayout(false);
            this.extensionsPage.ResumeLayout(false);
            this.pages.ResumeLayout(false);
            this.bar.ResumeLayout(false);
            this.bar.PerformLayout();
            this.panel.ResumeLayout(false);
            this.panel.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private DataGridViewTextBoxColumn Title;
        private DataGridViewTextBoxColumn Value;
        private DataGridViewTextBoxColumn Default;
        private DataGridViewTextBoxColumn Section;
        private DataGridViewTextBoxColumn Status;
        private DataGridViewTextBoxColumn ID;
        private DataGridViewTextBoxColumn extID;
        private DataGridViewTextBoxColumn extValue;
        private DataGridViewTextBoxColumn extSection;
        private DataGridViewTextBoxColumn extTitle;
        private DataGridViewTextBoxColumn extDefault;
        private DataGridViewTextBoxColumn extStatus;
    }
}
