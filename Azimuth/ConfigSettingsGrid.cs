// Shares named columns between runtime settings and Designer preview rows. Visual column order can change.

using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace Azimuth
{
    [ToolboxItem(false)]
    public class ConfigSettingsGrid : DataGridView
    {
        public ConfigSettingsGrid()
        {
            // Keep column headers neutral even when a row owns the current cell.
            // Native visual-style headers can highlight that column independently of SelectionBackColor, so use the standard unthemed cell painter.
            EnableHeadersVisualStyles = false;
            var header = ColumnHeadersDefaultCellStyle;
            header.SelectionBackColor = header.BackColor;
            header.SelectionForeColor = header.ForeColor;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime || DesignMode ||
                (FindForm() != null && FindForm().Site != null && FindForm().Site.DesignMode))
                BeginInvoke(new MethodInvoker(ShowDesignRows));
        }

        // The designer requires unique component names across both grids.
        // Keep one logical column key for each setting field.
        internal DataGridViewColumn GetSettingColumn(string key)
        {
            return Columns[Columns.Contains(key) ? key : "ext" + key];
        }

        internal static string GetSettingKey(DataGridViewColumn column)
        {
            return column.Name.StartsWith("ext", StringComparison.Ordinal)
                ? column.Name.Substring(3) : column.Name;
        }

        internal static DataGridViewCell GetSettingCell(DataGridViewRow row, string key)
        {
            var grid = (ConfigSettingsGrid)row.DataGridView;
            return row.Cells[grid.GetSettingColumn(key).Index];
        }

        internal DataGridViewRow AddSettingRow(string id, string value, string section,
            string title, string defaultValue, string status = null)
        {
            var row = Rows[Rows.Add()];
            GetSettingCell(row, "ID").Value = id;
            GetSettingCell(row, "Value").Value = value;
            GetSettingCell(row, "Section").Value = section;
            GetSettingCell(row, "Title").Value = title;
            GetSettingCell(row, "Default").Value = defaultValue;
            GetSettingCell(row, "Status").Value = status;
            return row;
        }

        private void ShowDesignRows()
        {
            if (IsDisposed || Rows.Count != 0 || Columns.Count != 6) return;
            if (Name == "extensionsGrid")
            {
                AddSettingRow("32", "1", "Notifications and UI", "Starting notification preferences", "1", "Default");
                AddSettingRow("71", " L ", "Notifications and UI", "Fleet commander prefix", " L ", "Default");
                AddSettingRow("125", "30", "Notifications and UI", "Autosave interval (minutes)", "30", "Default");
                return;
            }
            AddSettingRow("224", "2", "Combat", "Station attack behavior", "2", "Default");
            AddSettingRow("229", "1", "Combat", "Fighter combat maneuvers", "1", "Default");
            AddSettingRow("280", "10", "Combat", "Fighter turret firing delay (ms)", "10", "Default");
        }
    }
}
