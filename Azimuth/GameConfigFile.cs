// Maps editable XML entries to their original text offsets and replaces validated values without reformatting the file.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Azimuth
{
    internal sealed class GameConfigFile
    {
        private readonly byte[] original;
        private readonly string source;
        private readonly int[] lineStarts;
        private readonly bool hasBom;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        public readonly string PathName;
        public readonly string Page;
        internal string ContentFingerprint { get; }
        internal string DefinitionFingerprint { get; }
        public readonly List<XElement> Entries;
        public readonly Dictionary<string, string> Sections = new Dictionary<string, string>();

        public GameConfigFile(string path, string page)
        {
            PathName = path;
            Page = page;
            original = File.ReadAllBytes(path);
            hasBom = original.Take(3).SequenceEqual(Encoding.UTF8.GetPreamble());
            source = Utf8.GetString(original, hasBom ? 3 : 0, original.Length - (hasBom ? 3 : 0));
            var starts = new List<int> { 0 };
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] == '\r' && i + 1 < source.Length && source[i + 1] == '\n') i++;
                if (source[i] == '\r' || source[i] == '\n') starts.Add(i + 1);
            }
            lineStarts = starts.ToArray();
            XDocument doc = XDocument.Parse(source, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
            var settings = doc.Root.Elements("page").SingleOrDefault(p => (string)p.Attribute("id") == page);
            if (doc.Root.Name != "language" || settings == null) throw new InvalidDataException(X3Utils.Ui("GameConfigFile.MissingConfigurationPage.Message", page));
            Entries = settings.Elements("t").Where(IsSetting).ToList();
            if (Entries.Count == 0 || Entries.GroupBy(Id).Any(group => group.Count() > 1))
                throw new InvalidDataException(X3Utils.Ui("GameConfigFile.MissingSettingsOrDuplicateSettingIDsOn.Message", page));
            ContentFingerprint = ConfigReferenceStore.Hash(original);
            // Include page structure, IDs, comments and metadata, but not editable values.
            // The snapshot comes from the same bytes used to populate the editor.
            var definition = new XElement(doc.Root.Name, doc.Root.Attributes(), new XElement(settings));
            var editableIds = new HashSet<string>(Entries.Select(Id));
            foreach (var item in definition.Element("page").Elements("t"))
                if (editableIds.Contains(Id(item))) item.RemoveNodes();
            DefinitionFingerprint = ConfigReferenceStore.Hash(Utf8.GetBytes(definition.ToString(SaveOptions.DisableFormatting)));
            string section = null;
            foreach (var node in settings.Nodes())
            {
                var heading = node as XComment;
                var before = node.PreviousNode as XText;
                if (heading != null && (node.PreviousNode == null || (before != null && before.Value.Contains("\n"))))
                {
                    section = heading.Value.Trim();
                }
                var entry = node as XElement;
                if (entry != null && entry.Name == "t" && IsSetting(entry))
                    Sections.Add(Id(entry), section);
            }
        }

        public static string Id(XElement entry) => (string)entry.Attribute("id");

        private bool IsSetting(XElement entry)
        {
            int id;
            if (!int.TryParse(Id(entry), out id) || id < 0 || id >= 1000 || entry.HasElements) return false;
            return (Page == "9973" && id == 71) || IsInteger(entry.Value);
        }

        private static bool IsInteger(string value)
        {
            int number;
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
        }

        public void Validate(XElement entry, string value)
        {
            XmlConvert.VerifyXmlChars(value);
            if (!(Page == "9973" && Id(entry) == "71") && !IsInteger(value))
                throw new InvalidDataException(X3Utils.Ui("GameConfigFile.Setting.Message", Id(entry)));
        }

        public static string Description(XElement entry)
        {
            var next = entry.NextNode;
            var whitespace = next as XText;
            if (whitespace != null && !whitespace.Value.Contains("\n") && string.IsNullOrWhiteSpace(whitespace.Value))
                next = next.NextNode;
            var comment = next as XComment;
            return comment == null ? "" : comment.Value.Trim();
        }

        private byte[] Render(Dictionary<string, string> values)
        {
            // Work backwards in the original UTF-8 text. Re-serializing the document would
            // also rewrite unrelated declarations, entity spellings and line endings.
            var output = new StringBuilder(source);
            foreach (var entry in Enumerable.Reverse(Entries))
            {
                string value = values[Id(entry)];
                Validate(entry, value);
                if (value == entry.Value) continue;
                var info = (IXmlLineInfo)entry;
                int tag = lineStarts[info.LineNumber - 1] + info.LinePosition - 2;
                int start = source.IndexOf('>', tag) + 1;
                int end = source.IndexOf('<', start);
                if (start <= tag || end < start || source[tag] != '<' ||
                    string.CompareOrdinal(source, end, "</t>", 0, 4) != 0 ||
                    source[start - 2] == '/')
                    throw new InvalidDataException(X3Utils.Ui("GameConfigFile.UnsupportedXMLLayoutForSetting.Message", Id(entry)));
                string escaped = value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
                output.Remove(start, end - start).Insert(start, escaped);
            }

            string rendered = output.ToString();
            var parsed = XDocument.Parse(rendered, LoadOptions.PreserveWhitespace);
            var page = parsed.Root.Elements("page").Single(p => (string)p.Attribute("id") == Page);
            foreach (var t in page.Elements("t"))
            {
                string expected;
                if (values.TryGetValue(Id(t), out expected) && t.Value != expected)
                    throw new InvalidDataException(X3Utils.Ui("GameConfigFile.CouldNotVerifySetting.Message", Id(t)));
            }
            byte[] body = Utf8.GetBytes(rendered);
            return hasBom ? Encoding.UTF8.GetPreamble().Concat(body).ToArray() : body;
        }

        public void Save(Dictionary<string, string> values)
        {
            SaveAll(new[] { new KeyValuePair<GameConfigFile, Dictionary<string, string>>(this, values) });
        }

        // Validate and stage all files before replacing any. Backups remain available
        // after both a successful commit and an attempted rollback.
        internal static void SaveAll(IEnumerable<KeyValuePair<GameConfigFile, Dictionary<string, string>>> changes)
        {
            SaveAll(changes, (source, destination, backup) => File.Replace(source, destination, backup));
        }

        // Replacement delegate is also used by regression tests to simulate I/O failures.
        internal static void SaveAll(IEnumerable<KeyValuePair<GameConfigFile, Dictionary<string, string>>> changes,
            Action<string, string, string> replace)
        {
            var files = changes.ToList();
            if (files.Count == 0) return;
            if (files.Select(pair => Path.GetFullPath(pair.Key.PathName)).Distinct(StringComparer.OrdinalIgnoreCase).Count() != files.Count)
                throw new InvalidDataException(X3Utils.Ui("Config.DuplicateSavePath"));
            var rendered = files.ToDictionary(pair => pair.Key, pair => pair.Key.Render(pair.Value));
            var temps = new Dictionary<GameConfigFile, string>();
            var backups = new Dictionary<GameConfigFile, string>();
            var guards = new List<FileStream>();
            var attempted = new List<GameConfigFile>();
            using (var gate = new System.Threading.Mutex(false, @"Local\AzimuthConfigWrite"))
            {
                bool ownsLock;
                try { ownsLock = gate.WaitOne(0); }
                catch (System.Threading.AbandonedMutexException) { ownsLock = true; }
                if (!ownsLock) throw new IOException(X3Utils.Ui("GameConfigFile.AnotherEditorIsSavingAConfigurationTry"));
                try
                {
                    foreach (var pair in files)
                    {
                        var file = pair.Key;
                        string path = Path.GetFullPath(file.PathName);
                        var guard = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                        guards.Add(guard);
                        using (var bytes = new MemoryStream())
                        {
                            guard.CopyTo(bytes);
                            if (!file.original.SequenceEqual(bytes.ToArray()))
                                throw new IOException(path + ": " + X3Utils.Ui("GameConfigFile.TheConfigurationChangedOnDiskReopenIt"));
                        }
                        string temp = Path.Combine(Path.GetDirectoryName(path), Guid.NewGuid().ToString("N") + ".tmp");
                        temps.Add(file, temp);
                        File.WriteAllBytes(temp, rendered[file]);
                        backups.Add(file, path + "." + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)
                            + "-" + Guid.NewGuid().ToString("N") + ".bak");
                    }
                    foreach (var pair in files)
                    {
                        var file = pair.Key;
                        // A third-party rename can bypass a share-delete read handle.
                        if (!file.original.SequenceEqual(File.ReadAllBytes(file.PathName)))
                            throw new IOException(file.PathName + ": " + X3Utils.Ui("GameConfigFile.TheConfigurationChangedOnDiskReopenIt"));
                        attempted.Add(file);
                        replace(temps[file], file.PathName, backups[file]);
                    }
                }
                catch (Exception failure)
                {
                    var recoveryErrors = new List<string>();
                    foreach (var file in Enumerable.Reverse(attempted))
                    {
                        string backup = backups[file];
                        string restore = null;
                        try
                        {
                            // A failed replacement may have left the original intact.
                            if (File.Exists(file.PathName) && file.original.SequenceEqual(File.ReadAllBytes(file.PathName))) continue;
                            if (!File.Exists(backup) || !file.original.SequenceEqual(File.ReadAllBytes(backup)))
                                throw new IOException(X3Utils.Ui("Config.RecoveryBackupInvalid"));
                            // Never overwrite a third-party edit during recovery.
                            if (File.Exists(file.PathName) && !rendered[file].SequenceEqual(File.ReadAllBytes(file.PathName)))
                                throw new IOException(X3Utils.Ui("GameConfigFile.TheConfigurationChangedOnDiskReopenIt"));
                            restore = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file.PathName)), Guid.NewGuid().ToString("N") + ".tmp");
                            File.Copy(backup, restore);
                            if (File.Exists(file.PathName)) File.Replace(restore, file.PathName, null);
                            else File.Move(restore, file.PathName);
                            if (!file.original.SequenceEqual(File.ReadAllBytes(file.PathName)))
                                throw new IOException(X3Utils.Ui("Config.RecoveryBackupInvalid"));
                        }
                        catch (Exception recovery)
                        {
                            recoveryErrors.Add(file.PathName + " / " + backup + ": " + recovery.Message);
                        }
                        finally { DeleteTemporary(restore); }
                    }
                    if (recoveryErrors.Count != 0)
                        throw new IOException(X3Utils.Ui("Config.RollbackFailed", failure.Message, string.Join(Environment.NewLine, recoveryErrors)), failure);
                    if (attempted.Count != 0)
                        throw new IOException(X3Utils.Ui("Config.SaveRolledBack", failure.Message), failure);
                    throw;
                }
                finally
                {
                    foreach (var guard in guards) guard.Dispose();
                    foreach (string temp in temps.Values) DeleteTemporary(temp);
                    gate.ReleaseMutex();
                }
            }
        }

        private static void DeleteTemporary(string path)
        {
            // Cleanup must not turn a successful save into a reported failure.
            try { if (path != null && File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
