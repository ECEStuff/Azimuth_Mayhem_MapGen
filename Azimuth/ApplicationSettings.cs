using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Azimuth
{
    // All application preferences share the existing portable Settings.txt file.
    internal sealed class ApplicationSettings
    {
        private static readonly object Sync = new object();
        internal static readonly ApplicationSettings Current = new ApplicationSettings(
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Settings.txt"));
        private readonly string path;
        private const string Header = "# Azimuth Application Settings";
        // The section headings are presentation only; lookups still use exact keys.
        private static readonly string[][] Sections =
        {
            new[] { "Installation", "X3Root", "X3Save", "X3Music" },
            new[] { "Application", "FirstRun", "UiLanguage", "Theme" },
            new[] { "Map Display", "ShowMap", "ShowTerran", "ShowStats", "ShowNames", "ShowRaceRelations" },
            new[] { "Map Options", "ClusteredVoids", "ClusteredXenon", "LimitedEnclaves", "UseParticles" },
            new[] { "Galaxy Parameters", "EmptySpacePercent", "XenonPercent", "FogPercent" },
            new[] { "Galaxy Start", "GalaxyStart", "GalaxyExpansion", "SectorStatModifier" },
            new[] { "Sector Spread", "ArgonSpread", "BoronSpread", "SplitSpread", "ParanidSpread", "TeladiSpread", "TerranSpread" },
            new[] { "Galaxy Structure", "GalaxySize", "GateDensity", "MapType" },
            new[] { "Music", "MusicSelection" }
        };
        private const string ReferenceHeading = "[Configuration References]";
        private const string ReferenceComment = "# Automatically managed by Azimuth.";

        // Preserve the first occurrence (the existing reader's semantics).
		// Retain duplicate records as comments instead of silently discarding their values.
        private static List<string> Organize(IEnumerable<string> source)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            var other = new List<string>();
            var headings = new HashSet<string>(Sections.Select(section => "[" + section[0] + "]"), StringComparer.Ordinal)
                { "[Other Settings]", ReferenceHeading, Header, ReferenceComment };
            foreach (string line in source)
            {
                if (string.IsNullOrWhiteSpace(line) || headings.Contains(line)) continue;
                int separator = line.IndexOf('|');
                if (separator <= 0 || line.StartsWith("#", StringComparison.Ordinal) ||
                    line.StartsWith(";", StringComparison.Ordinal) || line.StartsWith("[", StringComparison.Ordinal))
                {
                    other.Add(line);
                    continue;
                }
                string key = line.Substring(0, separator);
                if (values.ContainsKey(key)) other.Add("# Duplicate (inactive): " + line);
                else values.Add(key, line);
            }
            var result = new List<string> { Header };
            foreach (var section in Sections)
            {
                result.Add("");
                result.Add("[" + section[0] + "]");
                foreach (string key in section.Skip(1))
                    if (values.TryGetValue(key, out string line))
                    {
                        result.Add(line);
                        values.Remove(key);
                    }
            }
            var references = values.Keys.Where(key => key.StartsWith("ConfigReference.", StringComparison.Ordinal))
                .OrderBy(key => key, StringComparer.Ordinal).ToList();
            var unknown = values.Keys.Except(references, StringComparer.Ordinal).OrderBy(key => key, StringComparer.Ordinal).ToList();
            if (other.Count != 0 || unknown.Count != 0)
            {
                result.Add("");
                result.Add("[Other Settings]");
                result.AddRange(other);
                result.AddRange(unknown.Select(key => values[key]));
            }
            result.Add("");
            result.Add(ReferenceHeading);
            result.Add(ReferenceComment);
            result.AddRange(references.Select(key => values[key]));
            return result;
        }

        // Initialize missing keys and migrate the layout in one atomic write.
        internal void EnsureAll(IDictionary<string, string> defaults)
        {
            lock (Sync)
            {
                var original = ReadLines();
                var lines = new List<string>(original);
                foreach (var pair in defaults)
                    if (!lines.Any(line => line.StartsWith(Prefix(pair.Key), StringComparison.Ordinal)))
                        lines.Add(SettingLine(pair.Key, pair.Value));
                WriteIfChanged(original, Organize(lines));
            }
        }

        // Batch operations (such as reset) are all-or-nothing at file level.
        internal void SetAll(IDictionary<string, string> values)
        {
            lock (Sync)
            {
                var original = ReadLines();
                var lines = new List<string>(original);
                foreach (var pair in values)
                {
                    int index = lines.FindIndex(line => line.StartsWith(Prefix(pair.Key), StringComparison.Ordinal));
                    string replacement = SettingLine(pair.Key, pair.Value);
                    if (index < 0) lines.Add(replacement);
                    else lines[index] = replacement;
                }
                WriteIfChanged(original, Organize(lines));
            }
        }

        private void WriteIfChanged(List<string> original, List<string> next)
        {
            if (!original.SequenceEqual(next)) WriteLines(next);
        }

        internal ApplicationSettings(string path)
        {
            this.path = Path.GetFullPath(path);
        }

        private List<string> ReadLines()
        {
            return File.Exists(path) ? File.ReadAllLines(path).ToList() : new List<string>();
        }

        private static string Prefix(string key) => key + "|";

        internal string Get(string key)
        {
            lock (Sync)
            {
                string prefix = Prefix(key);
                string line = ReadLines().FirstOrDefault(item => item.StartsWith(prefix, StringComparison.Ordinal));
                return line == null ? null : line.Substring(prefix.Length);
            }
        }

        internal void Ensure(string key, string value)
        {
            lock (Sync)
            {
                var lines = ReadLines();
                string prefix = Prefix(key);
                if (lines.Any(item => item.StartsWith(prefix, StringComparison.Ordinal))) return;
                lines.Add(SettingLine(key, value));
                WriteLines(Organize(lines));
            }
        }

        // Return false if an existing key was required but not found.
        internal bool Set(string key, string value, bool requireExisting = false)
        {
            lock (Sync)
            {
                var lines = ReadLines();
                string prefix = Prefix(key);
                int index = lines.FindIndex(item => item.StartsWith(prefix, StringComparison.Ordinal));
                if (index < 0 && requireExisting) return false;
                string replacement = SettingLine(key, value);
                if (index < 0) lines.Add(replacement);
                else if (lines[index] == replacement) return true;
                else lines[index] = replacement;
                WriteLines(Organize(lines));
                return true;
            }
        }

        internal void Remove(string key)
        {
            lock (Sync)
            {
                var lines = ReadLines();
                string prefix = Prefix(key);
                if (lines.RemoveAll(item => item.StartsWith(prefix, StringComparison.Ordinal)) != 0)
                    WriteLines(Organize(lines));
            }
        }

        private static string SettingLine(string key, string value)
        {
            if (string.IsNullOrEmpty(key) || key.IndexOfAny(new[] { '|', '\r', '\n' }) >= 0)
                throw new ArgumentException("Invalid settings key.", nameof(key));
            if (value != null && value.IndexOfAny(new[] { '\r', '\n' }) >= 0)
                throw new ArgumentException("Settings values must occupy one line.", nameof(value));
            return Prefix(key) + value;
        }

        private void WriteLines(List<string> lines)
        {
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllLines(temp, lines);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
