// Edits both installed configuration pages in one session. Each grid retains its own original XML and reference defaults.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Azimuth
{
    internal sealed partial class GameConfigEditor : Form
    {
        private readonly Dictionary<TabPage, GameConfigFile> files = new Dictionary<TabPage, GameConfigFile>();
        private readonly Dictionary<TabPage, string> sectionFilters = new Dictionary<TabPage, string>();
        private readonly Dictionary<TabPage, string> searchFilters = new Dictionary<TabPage, string>();
        private readonly Dictionary<TabPage, bool> customizedFilters = new Dictionary<TabPage, bool>();
        private readonly ConfigReferenceStore references = new ConfigReferenceStore(ApplicationSettings.Current);
        private readonly Dictionary<TabPage, string> activeReferences = new Dictionary<TabPage, string>();
        private TabPage activePage;
        private bool changingPage;
        private GameConfigFile file => files[activePage];
        private ConfigSettingsGrid grid => GridFor(activePage);

        private ConfigSettingsGrid GridFor(TabPage page) => page == extensionsPage ? extensionsGrid : mayhemGrid;
        private IEnumerable<TabPage> InstalledPages => pages.TabPages.Cast<TabPage>().Where(files.ContainsKey);
        private bool saved;

        // Buffer the entire dark editor's native child-window painting, not just individual controls. Keep Light and High Contrast on their normal path.
        protected override CreateParams CreateParams
        {
            get
            {
                var parameters = base.CreateParams;
                var palette = ThemeManager.Palette;
                if (palette != null && !palette.HighContrast &&
                    System.ComponentModel.LicenseManager.UsageMode != System.ComponentModel.LicenseUsageMode.Designtime &&
                    !DesignMode)
                {
                    const int WS_EX_COMPOSITED = 0x02000000;
                    parameters.ExStyle |= WS_EX_COMPOSITED;
                }
                return parameters;
            }
        }

        public GameConfigEditor()
        {
            InitializeComponent();
            ThemeManager.Attach(this);

            // Keep the larger default editor usable on smaller displays.
            Rectangle workingArea = Screen.FromControl(this).WorkingArea;
            if (Width > workingArea.Width || Height > workingArea.Height)
                Size = new Size(Math.Min(Width, workingArea.Width),
                    Math.Min(Height, workingArea.Height));
        }

        public GameConfigEditor(string folder, string language) : this()
        {
            X3Utils.SetControlChildrenText(this);
            Text = X3Utils.Ui("GameConfigEditor.AzimuthConfiguration.Message", folder);
            referenceButton.Text = X3Utils.Ui("Config.ReferenceFile");
            referenceButton.ToolTipText = X3Utils.Ui("Config.ReferenceHint");
            customizedFilter.Text = X3Utils.Ui("Config.CustomizedOnly");
            LoadPage(mayhemPage, "9972", folder, language);
            LoadPage(extensionsPage, "9973", folder, language);
            if (files.Count == 0) throw new FileNotFoundException(X3Utils.Ui("Config.NoInstalledPages", folder));
            pages.SelectedTab = InstalledPages.First();
            ActivatePage();
            pages.Deselecting += (sender, e) =>
            {
                if (!grid.EndEdit()) { e.Cancel = true; return; }
                sectionFilters[activePage] = Convert.ToString(sections.SelectedItem);
                searchFilters[activePage] = search.Text;
                customizedFilters[activePage] = customizedFilter.Checked;
            };
            pages.Selecting += (sender, e) => { if (e.TabPage == null || !files.ContainsKey(e.TabPage)) e.Cancel = true; };
            pages.SelectedIndexChanged += (sender, e) => ActivatePage();
            WireEvents();
            Shown += (sender, e) =>
            {
                // Reference restoration may open another modal dialog. Ensure its owner has finished painting first, then repaint after any resulting grid changes.
                Refresh();
                foreach (var tab in InstalledPages) RestoreRememberedReference(tab);
                FilterRows();
                UpdateDetails();
                Refresh();
            };
        }

        private void LoadPage(TabPage tab, string page, string folder, string language)
        {
            string path = ConfigResourceLanguages.FilePath(folder, page, language);
            var target = GridFor(tab);
            if (!File.Exists(path))
            {
                tab.Text += " — " + X3Utils.Ui("Config.PageMissing");
                target.Enabled = false;
                return;
            }
            var file = new GameConfigFile(path, page);
            files.Add(tab, file);
            // Bundled Expanded files provide fallback section labels only.
            var sectionReferences = new List<GameConfigFile>();
            string defaultsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConfigDefaults");
            foreach (string referencePath in ConfigResourceLanguages.SectionReferencePaths(defaultsFolder, page, language))
            {
                try { sectionReferences.Add(new GameConfigFile(referencePath, page)); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                    ex is InvalidDataException || ex is System.Xml.XmlException || ex is System.Text.DecoderFallbackException)
                {
                    // Optional bundled labels must not prevent editing the installed resource.
                    System.Diagnostics.Trace.TraceWarning("Could not read section labels from {0}: {1}", referencePath, ex.Message);
                }
            }
            foreach (DataGridViewColumn column in target.Columns)
                column.HeaderText = X3Utils.Ui("Config.Column." + ConfigSettingsGrid.GetSettingKey(column));
            string catalogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ConfigDefaults", "SettingNames.json");
            var titleCatalog = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(File.ReadAllText(catalogPath));
            var titles = new Dictionary<string, string>(titleCatalog[page]);
            if (X3Utils.GetUiLanguage() == "07")
            {
                string translatedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "ConfigDefaults", "SettingNames_07.json");
                if (File.Exists(translatedPath))
                {
                    var translated = JsonConvert.DeserializeObject<Dictionary<string, Dictionary<string, string>>>(
                        File.ReadAllText(translatedPath));
                    Dictionary<string, string> translatedPage;
                    if (translated != null && translated.TryGetValue(page, out translatedPage))
                        foreach (var title in translatedPage)
                            if (!string.IsNullOrWhiteSpace(title.Value)) titles[title.Key] = title.Value;
                }
            }
            foreach (var entry in file.Entries)
            {
                string description = GameConfigFile.Description(entry).Replace("manoeuvre", "maneuver");
                string id = GameConfigFile.Id(entry);
                string section = file.Sections[id];
                foreach (var sectionReference in sectionReferences)
                {
                    if (!string.IsNullOrWhiteSpace(section)) break;
                    sectionReference.Sections.TryGetValue(id, out section);
                }
                if (string.IsNullOrWhiteSpace(section)) section = X3Utils.Ui("GameConfigEditor.General");
                string heading = section;
                section = section.Split(':')[0].Trim();
                string title, defaultValue;
                title = X3Utils.GetLocalizedText("Config.Setting." + page + "." + id);
                if (title == null && !titles.TryGetValue(id, out title))
                    title = description.Length > 0 ? description : X3Utils.Ui("GameConfigEditor.Setting.Message", id);
                defaultValue = ConfigDefaultResolver.FromDescription(file, entry);
                bool knownDefault = defaultValue != null;
                var row = target.AddSettingRow(id, entry.Value, section, title, knownDefault ? defaultValue : "—");
                ConfigSettingsGrid.GetSettingCell(row, "Default").Tag = defaultValue;
                ConfigSettingsGrid.GetSettingCell(row, "Default").ToolTipText = X3Utils.Ui(knownDefault ? "Config.DefaultComment" : "Config.DefaultUnknown");
                ConfigSettingsGrid.GetSettingCell(row, "Section").Tag = heading;
                ConfigSettingsGrid.GetSettingCell(row, "Section").ToolTipText = heading;
                row.Tag = entry;
                ConfigSettingsGrid.GetSettingCell(row, "Title").ToolTipText = description;
                UpdateStatus(row);
            }
        }

        private void pages_DrawItem(object sender, DrawItemEventArgs e)
        {
            ThemeManager.DrawTabHeader(pages, e);
        }

        private void ActivatePage()
        {
            if (pages.SelectedTab == null || !files.ContainsKey(pages.SelectedTab)) return;
            changingPage = true;
            try
            {
                activePage = pages.SelectedTab;
                Text = X3Utils.Ui("GameConfigEditor.AzimuthConfiguration.Message", file.PathName);
                sections.Items.Clear();
                sections.Items.Add(X3Utils.Ui("Config.AllSections"));
                foreach (string section in grid.Rows.Cast<DataGridViewRow>().Select(row => (string)ConfigSettingsGrid.GetSettingCell(row, "Section").Value).Distinct())
                    sections.Items.Add(section);
                string previous;
                sections.SelectedIndex = sectionFilters.TryGetValue(activePage, out previous) && sections.Items.Contains(previous)
                    ? sections.Items.IndexOf(previous) : 0;
                search.Text = searchFilters.TryGetValue(activePage, out previous) ? previous : "";
                bool customized;
                customizedFilter.Checked = customizedFilters.TryGetValue(activePage, out customized) && customized;
            }
            finally { changingPage = false; }
            FilterRows();
            UpdateDetails();
        }

        private void WireEvents()
        {
            sections.SelectedIndexChanged += (s, e) => FilterRows();
            search.TextChanged += (s, e) => FilterRows();
            customizedFilter.CheckedChanged += (s, e) => FilterRows();
            chooseReference.Click += (s, e) => Run(SelectReference);
            clearReference.Click += (s, e) => Run(ClearReference);
            loadPreset.Click += (s, e) => Run(Import);
            savePreset.Click += (s, e) => Run(Export);
            restoreSelected.Click += (s, e) =>
            {
                var row = grid.CurrentRow;
                if (row == null || ConfigSettingsGrid.GetSettingCell(row, "Default").Tag == null) return;
                if (!grid.EndEdit()) return;
                ConfigSettingsGrid.GetSettingCell(row, "Value").Value = ConfigSettingsGrid.GetSettingCell(row, "Default").Tag;
                FilterRows();
            };
            restoreFile.Click += (s, e) => Run(() =>
            {
                if (NativeTaskDialog.Show(this, X3Utils.Ui("GameConfigEditor.RestoreAllMatchingSettingsIn.Message", file.Page), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.ResetPageQuestion"), width: 300) == DialogResult.Yes)
                    ApplyValues(KnownDefaults());
            });
            cancelClose.Click += (s, e) => Close();
            saveClose.Click += (s, e) => Run(() =>
            {
                var changes = new List<KeyValuePair<GameConfigFile, Dictionary<string, string>>>();
                foreach (var tab in InstalledPages)
                {
                    var values = Values(tab);
                    if (IsDirty(tab)) changes.Add(new KeyValuePair<GameConfigFile, Dictionary<string, string>>(files[tab], values));
                }
                GameConfigFile.SaveAll(changes);
                saved = true;
                Close();
            });
            foreach (var tab in InstalledPages)
            {
                var target = GridFor(tab);
                target.SelectionChanged += (sender, e) => { if (tab == activePage) UpdateDetails(); };
                target.CellValueChanged += (sender, e) =>
                {
                    if (e.RowIndex >= 0 && e.ColumnIndex == target.GetSettingColumn("Value").Index)
                    {
                        UpdateStatus(target.Rows[e.RowIndex]);
                        if (tab == activePage) UpdateDetails();
                    }
                };
            }
            UpdateDetails();
            FormClosing += (sender, e) =>
            {
                if (saved) return;
                bool unfinished = InstalledPages.Any(tab => !GridFor(tab).EndEdit());
                if (unfinished || InstalledPages.Any(IsDirty))
                    e.Cancel = NativeTaskDialog.Show(this, string.Empty, X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("GameConfigEditor.DiscardUnsavedConfigurationChanges"), width: 260) != DialogResult.Yes;
            };
        }

        private void FilterRows()
        {
            if (changingPage || !grid.EndEdit()) return;
            var selected = grid.CurrentRow;
            grid.CurrentCell = null;
            foreach (DataGridViewRow row in grid.Rows)
            {
                string baseline = ConfigSettingsGrid.GetSettingCell(row, "Default").Tag as string;
                bool customized = baseline != null && Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Value").Value) != baseline;
                row.Visible = (!customizedFilter.Checked || customized) &&
                    (sections.SelectedIndex == 0 || Equals(ConfigSettingsGrid.GetSettingCell(row, "Section").Value, sections.SelectedItem)) &&
                    new[] { Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "ID").Value), Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Section").Value),
                        Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Title").Value), ConfigSettingsGrid.GetSettingCell(row, "Title").ToolTipText }
                        .Any(term => term.IndexOf(search.Text, StringComparison.OrdinalIgnoreCase) >= 0);
            }
            var next = selected != null && selected.Visible ? selected : grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(row => row.Visible);
            if (next != null) grid.CurrentCell = ConfigSettingsGrid.GetSettingCell(next, "Title");
            UpdateDetails();
        }

        private Dictionary<string, string> KnownDefaults() => KnownDefaults(activePage);

        private Dictionary<string, string> KnownDefaults(TabPage tab)
        {
            return GridFor(tab).Rows.Cast<DataGridViewRow>().Where(row => ConfigSettingsGrid.GetSettingCell(row, "Default").Tag != null)
                .ToDictionary(row => (string)ConfigSettingsGrid.GetSettingCell(row, "ID").Value, row => (string)ConfigSettingsGrid.GetSettingCell(row, "Default").Tag);
        }

        private static GameConfigFile OpenReference(GameConfigFile installed, string path)
        {
            if (string.Equals(Path.GetFullPath(path), Path.GetFullPath(installed.PathName), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(X3Utils.Ui("Config.ReferenceSameFile"));
            var candidate = new GameConfigFile(path, installed.Page);
            var values = candidate.Entries.ToDictionary(GameConfigFile.Id, entry => entry.Value);
            bool matched = false;
            foreach (var entry in installed.Entries)
            {
                string value;
                if (!values.TryGetValue(GameConfigFile.Id(entry), out value)) continue;
                installed.Validate(entry, value);
                matched = true;
            }
            if (!matched) throw new InvalidDataException(X3Utils.Ui("GameConfigEditor.NoMatchingSettingIDs"));
            return candidate;
        }

        // Native TaskDialog width is expressed in dialog units, not pixels.

        private void SelectReference()
        {
            if (!grid.EndEdit()) return;
            using (var dialog = new OpenFileDialog { Filter = "XML|*.xml", Title = X3Utils.Ui("Config.ReferenceFile") })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var candidate = OpenReference(file, dialog.FileName);
                if (NativeTaskDialog.Show(this, X3Utils.Ui("Config.ReferenceConfirm", dialog.FileName), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Config.ReferenceConfirm.Heading"), width: 300) != DialogResult.Yes) return;
                references.Remember(file, candidate);
                ApplyReference(activePage, candidate);
                FilterRows();
                UpdateDetails();
            }
        }

        private void RestoreRememberedReference(TabPage tab)
        {
            var installed = files[tab];
            try
            {
                var record = references.Read(installed);
                if (record == null) return;
                string path = (string)record.Attribute("path");
                var candidate = OpenReference(installed, path);
                if (!ConfigReferenceStore.Matches(record, installed, candidate))
                {
                    if (NativeTaskDialog.Show(this, X3Utils.Ui("Config.ReferenceChanged", installed.PathName, path), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Config.ReferenceChanged.Heading"), width: 320) != DialogResult.Yes) return;
                    references.Remember(installed, candidate);
                }
                ApplyReference(tab, candidate);
            }
            catch (Exception ex)
            {
                // A missing, unreadable, or invalid record/reference must never prevent editing.
                NativeTaskDialog.Show(this, X3Utils.Ui("Config.ReferenceUnavailable", installed.PathName, ex.Message), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning, mainInstruction: X3Utils.Ui("Config.ReferenceUnavailable.Heading"), width: 320);
            }
        }

        private void ClearReference()
        {
            if (!grid.EndEdit()) return;
            references.Clear(file);
            ApplyReference(activePage, null);
            FilterRows();
            UpdateDetails();
        }

        private void ApplyReference(TabPage tab, GameConfigFile candidate)
        {
            var installed = files[tab];
            var values = candidate == null ? new Dictionary<string, string>() :
                candidate.Entries.ToDictionary(GameConfigFile.Id, entry => entry.Value);
            foreach (DataGridViewRow row in GridFor(tab).Rows)
            {
                string value;
                bool fromReference = values.TryGetValue((string)ConfigSettingsGrid.GetSettingCell(row, "ID").Value, out value);
                if (!fromReference) value = ConfigDefaultResolver.FromDescription(installed, (XElement)row.Tag);
                ConfigSettingsGrid.GetSettingCell(row, "Default").Tag = value;
                ConfigSettingsGrid.GetSettingCell(row, "Default").Value = value ?? "—";
                ConfigSettingsGrid.GetSettingCell(row, "Default").ToolTipText = fromReference ? candidate.PathName :
                    X3Utils.Ui(value == null ? "Config.DefaultUnknown" : "Config.DefaultComment");
                UpdateStatus(row);
            }
            if (candidate == null) activeReferences.Remove(tab);
            else activeReferences[tab] = candidate.PathName;
        }

        // Compare against both baselines: the reference default controls Customized; the installed XML controls Unsaved.
        private static void UpdateStatus(DataGridViewRow row)
        {
            string value = Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Value").Value);
            string baseline = ConfigSettingsGrid.GetSettingCell(row, "Default").Tag as string;
            bool edited = value != ((XElement)row.Tag).Value;
            string comparison = baseline == null ? X3Utils.Ui("GameConfigEditor.NoReference") : value == baseline ? X3Utils.Ui("GameConfigEditor.Default") : X3Utils.Ui("GameConfigEditor.Customized");
            ConfigSettingsGrid.GetSettingCell(row, "Status").Value = edited ? comparison + X3Utils.Ui("GameConfigEditor.Unsaved") : comparison;
        }

        private void UpdateDetails()
        {
            if (changingPage || activePage == null) return;
            string referencePath;
            referenceButton.ToolTipText = activeReferences.TryGetValue(activePage, out referencePath)
                ? referencePath : X3Utils.Ui("Config.ReferenceHint");
            var row = grid.CurrentRow;
            restoreSelected.Enabled = row != null && ConfigSettingsGrid.GetSettingCell(row, "Default").Tag != null;
            if (row == null)
            {
                detailTitle.Text = detailMeta.Text = string.Empty;
                details.Clear();
                return;
            }
            string heading = Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Section").Tag);
            detailTitle.Text = Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Title").Value);
            detailMeta.Text = ConfigSettingsGrid.GetSettingCell(row, "Section").Value + "  ·  " + file.Page + " / " + ConfigSettingsGrid.GetSettingCell(row, "ID").Value;
            int separator = heading.IndexOf(':');
            details.Text = ConfigSettingsGrid.GetSettingCell(row, "Title").ToolTipText;
            details.AppendText(Environment.NewLine + Environment.NewLine + ConfigSettingsGrid.GetSettingCell(row, "Default").ToolTipText);
            if (separator >= 0)
                details.AppendText(Environment.NewLine + Environment.NewLine + heading.Substring(separator + 1).Trim());
            details.Select(0, 0);
            details.ScrollToCaret();
        }

        private bool IsDirty(TabPage tab) => GridFor(tab).Rows.Cast<DataGridViewRow>().Any(row =>
            Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Value").Value) != ((XElement)row.Tag).Value);

        private Dictionary<string, string> Values(TabPage tab)
        {
            var target = GridFor(tab);
            if (!target.EndEdit()) throw new InvalidDataException(X3Utils.Ui("Config.FinishEdit"));
            var values = new Dictionary<string, string>();
            foreach (DataGridViewRow row in target.Rows)
            {
                var entry = (XElement)row.Tag;
                string value = Convert.ToString(ConfigSettingsGrid.GetSettingCell(row, "Value").Value);
                files[tab].Validate(entry, value);
                values.Add(GameConfigFile.Id(entry), value);
            }
            return values;
        }

        private void Export()
        {
            var scope = new[] { activePage }.AsEnumerable();
            bool customizedOnly;
            using (var options = new ConfigPresetExportDialog())
            {
                if (options.ShowOptions(this, files.Count > 1, file.Page) != DialogResult.OK) return;
                if (options.ExportBothPages) scope = InstalledPages;
                customizedOnly = options.CustomizedOnly;
            }
            var preset = new Dictionary<string, Dictionary<string, string>>();
            int unknown = 0;
            foreach (var tab in scope)
            {
                var values = Values(tab);
                if (customizedOnly)
                {
                    var baseline = KnownDefaults(tab);
                    unknown += values.Keys.Count(id => !baseline.ContainsKey(id));
                    values = values.Where(pair => baseline.ContainsKey(pair.Key) && baseline[pair.Key] != pair.Value)
                        .ToDictionary(pair => pair.Key, pair => pair.Value);
                }
                preset.Add(files[tab].Page, values);
            }
            if (unknown > 0 && NativeTaskDialog.Show(this, X3Utils.Ui("Config.ExportUnknown", unknown), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.ExportPresetQuestion"), width: 280) != DialogResult.Yes) return;
            using (var dialog = new SaveFileDialog { Filter = X3Utils.Ui("GameConfigEditor.AzimuthPresetJson"),
                FileName = preset.Count > 1 ? "mayhem-preset.json" : preset.Keys.Single() + "-preset.json" })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                File.WriteAllText(dialog.FileName, JsonConvert.SerializeObject(preset, Formatting.Indented));
            }
        }

        private void Import()
        {
            using (var dialog = new OpenFileDialog { Title = X3Utils.Ui("GameConfigEditor.LoadAzimuthPreset"), Filter = X3Utils.Ui("GameConfigEditor.AzimuthPresetJson") })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var preset = JObject.Parse(File.ReadAllText(dialog.FileName), new JsonLoadSettings
                { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                var matching = new Dictionary<TabPage, Dictionary<string, string>>();
                var unmatched = new List<string>();
                foreach (var property in preset.Properties())
                {
                    var obj = property.Value as JObject;
                    if (obj == null) throw new InvalidDataException(X3Utils.Ui("Config.InvalidPresetPage", property.Name));
                    var tab = InstalledPages.FirstOrDefault(item => files[item].Page == property.Name);
                    var entries = tab == null ? null : files[tab].Entries.ToDictionary(GameConfigFile.Id);
                    var values = new Dictionary<string, string>();
                    foreach (var setting in obj.Properties())
                    {
                        string id = property.Name + "/" + setting.Name;
                        if (setting.Value.Type != JTokenType.String)
                            throw new InvalidDataException(X3Utils.Ui("Config.InvalidPresetValue", id));
                        if (entries == null || !entries.ContainsKey(setting.Name)) { unmatched.Add(id); continue; }
                        string value = (string)setting.Value;
                        files[tab].Validate(entries[setting.Name], value);
                        values.Add(setting.Name, value);
                    }
                    if (tab == null && !obj.HasValues) unmatched.Add(property.Name);
                    // An explicitly empty installed page is valid (for reset-and-apply).
                    // Do not reset an installed page containing only unmatched IDs.
                    if (tab != null && (values.Count > 0 || !obj.HasValues)) matching.Add(tab, values);
                }
                if (matching.Count == 0) throw new InvalidDataException(X3Utils.Ui("GameConfigEditor.NoMatchingSettingIDs"));
                if (unmatched.Count > 0 && NativeTaskDialog.Show(this, X3Utils.Ui("Config.UnmatchedPreset", string.Join(", ", unmatched)), X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2, mainInstruction: X3Utils.Ui("Dialog.ImportPresetQuestion"), width: 340) != DialogResult.Yes) return;
                bool resetBeforeImport;
                using (var options = new ConfigPresetImportDialog())
                {
                    if (options.ShowOptions(this) != DialogResult.OK) return;
                    resetBeforeImport = options.ResetBeforeImport;
                }
                var plans = new Dictionary<TabPage, Dictionary<string, string>>();
                foreach (var pair in matching)
                {
                    var result = resetBeforeImport ? KnownDefaults(pair.Key) : new Dictionary<string, string>();
                    foreach (var value in pair.Value) result[value.Key] = value.Value;
                    plans.Add(pair.Key, result);
                }
                // Preflight both pages before touching any row.
                foreach (var pair in plans) ValidateValues(pair.Key, pair.Value);
                foreach (var pair in plans) SetValues(pair.Key, pair.Value);
                FilterRows();
            }
        }

        private void ApplyValues(Dictionary<string, string> values)
        {
            ValidateValues(activePage, values);
            SetValues(activePage, values);
            FilterRows();
        }

        private void ValidateValues(TabPage tab, Dictionary<string, string> values)
        {
            var target = GridFor(tab);
            if (!target.EndEdit()) throw new InvalidDataException(X3Utils.Ui("Config.FinishEdit"));
            var entries = files[tab].Entries.ToDictionary(GameConfigFile.Id);
            foreach (var pair in values) files[tab].Validate(entries[pair.Key], pair.Value);
        }

        private void SetValues(TabPage tab, Dictionary<string, string> values)
        {
            foreach (DataGridViewRow row in GridFor(tab).Rows)
            {
                string value;
                if (values.TryGetValue((string)ConfigSettingsGrid.GetSettingCell(row, "ID").Value, out value)) ConfigSettingsGrid.GetSettingCell(row, "Value").Value = value;
            }
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception ex) { NativeTaskDialog.Show(this, ex.Message, X3Utils.Ui("GameConfigEditor.ConfigurationEditor"),
                MessageBoxButtons.OK, MessageBoxIcon.Error, width: 320); }
        }
    }
}
