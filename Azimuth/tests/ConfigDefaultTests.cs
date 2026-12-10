using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Azimuth
{
    internal static class ConfigDefaultTests
    {
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Main(string[] args)
        {
            string folder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            try
            {
                string path = Path.Combine(folder, "9972-L044.xml");
                string original = "<language><page id=\"9972\">\r\n" +
                    "<t id=\"1\">99</t> <!-- description (default: 12) -->\r\n" +
                    "<t id=\"2\">9</t> <!-- (Zero Hour default: 1, base default: 0) -->\r\n" +
                    "<t id=\"3\">3</t> <!-- (FoF default: 2) -->\r\n" +
                    "<t id=\"4\">0</t> <!-- (Default: 1, disable with 0) -->\r\n" +
                    "<t id=\"5\">5</t> <!-- no known value -->\r\n" +
                    "<t id=\"6\">6</t> <!-- (default: 2147483648) -->\r\n" +
                    "<t id=\"7\">7</t> <!-- (default: 2, for another edition) -->\r\n" +
                    "<t id=\"8\">99</t> <!-- Default import threshold for player. (default: 20) -->\r\n" +
                    "<t id=\"9\">99</t> <!-- Default export threshold for player. (default: 10) -->\r\n" +
                    "<t id=\"10\">9</t> <!-- (Expanded default: 10; default: 40) -->\r\n" +
                    "<t id=\"11\">9</t> <!-- (Zero Hour default: 10, base default: 0) -->\r\n" +
                    "<t id=\"12\">9</t> <!-- (default 1) or (default 2) -->\r\n" +
                    "<t id=\"13\">9</t> <!-- (default: ' L ') -->\r\n" +
                    "</page></language>";
                File.WriteAllText(path, original);
                var file = new GameConfigFile(path, "9972");
                string[] expected = { "12", null, null, "1", null, null, null, "20", "10", null, null, null, null };
                Check(file.Entries.Select(e => ConfigDefaultResolver.FromDescription(file, e)).SequenceEqual(expected), "Default resolution failed.");
                var values = file.Entries.ToDictionary(GameConfigFile.Id, e => e.Value);
                values["1"] = "12";
                file.Save(values);
                Check(File.ReadAllText(path) == original.Replace("<t id=\"1\">99</t>", "<t id=\"1\">12</t>"), "Save changed unrelated XML.");
                string backup = Directory.GetFiles(folder, "*.bak").Single();
                Check(File.ReadAllText(backup) == original, "Backup did not preserve original.");
                bool refused = false;
                try { file.Save(values); } catch (IOException) { refused = true; }
                Check(refused, "Stale editor overwrote a changed file.");
                string extensionPath = Path.Combine(folder, "9973-L044.xml");
                string extension = "<language><page id=\"9973\">\r\n" +
                    "<t id=\"71\">ALT</t><!-- Prefix to rename fleet commanders. (default: ' L ') -->\r\n" +
                    "<t id=\"128\">4</t> <!-- Maximum Trade Range user setting default for new outposts. (Default: 8) -->\r\n" +
                    "</page></language>";
                File.WriteAllText(extensionPath, extension);
                var extensionFile = new GameConfigFile(extensionPath, "9973");
                Check(extensionFile.Entries.Select(e => ConfigDefaultResolver.FromDescription(extensionFile, e))
                    .SequenceEqual(new[] { " L ", "8" }), "String default or descriptive default resolution failed.");
                var extensionValues = extensionFile.Entries.ToDictionary(GameConfigFile.Id, e => ConfigDefaultResolver.FromDescription(extensionFile, e));
                extensionFile.Save(extensionValues);
                Check(File.ReadAllText(extensionPath) == extension.Replace(">ALT</t>", "> L </t>").Replace(">4</t>", ">8</t>"), "Reset failed to preserve prefix whitespace or unrelated XML.");
                File.WriteAllText(extensionPath, extension.Replace("Prefix to rename fleet commanders. (default: ' L ')",
                    "prefix to rename fleet commanders (default ' L '. The leading space sorts commanders on top in the sector view ship list. Disable prefix with '0')"));
                extensionFile = new GameConfigFile(extensionPath, "9973");
                Check(ConfigDefaultResolver.FromDescription(extensionFile, extensionFile.Entries.First()) == " L ", "Legacy prefix comment failed.");
                File.WriteAllText(extensionPath, extension.Replace("(default: ' L ')", "(Expanded default: ' L ', base default: '0')"));
                extensionFile = new GameConfigFile(extensionPath, "9973");
                Check(ConfigDefaultResolver.FromDescription(extensionFile, extensionFile.Entries.First()) == null, "Ambiguous quoted default accepted.");

                if (args.Length > 0)
                {
                    foreach (string page in new[] { "9972", "9973" })
                    {
                        var bundled = new GameConfigFile(Path.Combine(args[0], page + "-L044.xml"), page);
                        var defaults = bundled.Entries.ToDictionary(GameConfigFile.Id, e => ConfigDefaultResolver.FromDescription(bundled, e));
                        Check(defaults.All(pair => pair.Value != null), "Unresolved bundled defaults on page " + page + ": " + string.Join(", ", defaults.Where(pair => pair.Value == null).Select(pair => pair.Key)));
                        var expectedDefaults = page == "9972" ? new Dictionary<string, string>
                        {
                            { "229", "1" }, { "280", "10" }, { "281", "10" }, { "282", "10" }, { "235", "20" }, { "236", "10" }
                        } : new Dictionary<string, string> { { "71", " L " }, { "128", "8" } };
                        Check(expectedDefaults.All(pair => defaults[pair.Key] == pair.Value), "Incorrect standardized defaults on page " + page);
                        var russian = new GameConfigFile(Path.Combine(args[0], page + "-L007.xml"), page);
                        var russianDefaults = russian.Entries.ToDictionary(GameConfigFile.Id, e => ConfigDefaultResolver.FromDescription(russian, e));
                        Check(defaults.Count == russianDefaults.Count && defaults.All(pair =>
                            russianDefaults.ContainsKey(pair.Key) && russianDefaults[pair.Key] == pair.Value),
                            "Russian bundled defaults differ on page " + page);
                        var russianValues = russian.Entries.ToDictionary(GameConfigFile.Id, e => e.Value);
                        Check(bundled.Entries.All(e => russianValues[GameConfigFile.Id(e)] == e.Value),
                            "Russian bundled setting values differ on page " + page);
                        Check(ConfigResourceLanguages.SectionReferencePaths(args[0], page, "7")
                            .SequenceEqual(new[] { Path.Combine(args[0], page + "-L007.xml"), Path.Combine(args[0], page + "-L044.xml") }),
                            "Matching bundled section reference not preferred.");
                        Check(ConfigResourceLanguages.SectionReferencePaths(args[0], page, "123")
                            .SequenceEqual(new[] { Path.Combine(args[0], page + "-L044.xml") }),
                            "Unknown resource language did not fall back to English.");
                        Check(ConfigResourceLanguages.SectionReferencePaths(args[0], page, "44").Length == 1,
                            "Duplicate English section reference.");
                    }
                }
                TestGenerationPreferences(folder);
                TestReferences(folder);
                TestCoordinatedSave(folder);
                Console.WriteLine("Configuration default, reference, resource language, backup, coordinated save and generation preference tests passed.");
            }
            finally { Directory.Delete(folder, true); }
        }

        private static void TestGenerationPreferences(string folder)
        {
            string path = Path.Combine(folder, "GenerationSettings.txt");
            string reference = "<reference path=\"D:\\Original\" hash=\"test\" />";
            File.WriteAllLines(path, new[]
            {
                "XenonPercent|6", "X3Root|D:\\Games\\X3", "FirstRun|Done", "Theme|Dark",
                "EmptySpacePercent|25", "EmptySpacePercent|40", "X3Save|D:\\Saves", "X3Music|D:\\Music",
                "ShowRaceRelations|1", "ShowStats|0", "ConfigReference.test|" + reference,
                "UnknownPreference|a|b", "# User comment", "FogPercent|17", "GalaxySize|Medium"
            });
            var settings = new ApplicationSettings(path);
            var preferences = new GenerationPreferences(settings);
            preferences.Initialize("07");
            Check(settings.Get("UiLanguage") == "07", "Legacy UI language lost during migration.");
            Check(preferences.GetInt("EmptySpacePercent") == 25 && preferences.GetInt("XenonPercent") == 6,
                "Slider values lost during migration.");
            Check(preferences.GetInt("FogPercent") == 0 && settings.Get("FogPercent") == "17",
                "Invalid value did not fall back safely or migration overwrote a value.");
            Check(preferences.Get("GalaxySize") == "Medium" && preferences.Get("MusicSelection") == "Litcube",
                "Existing choice lost or missing default not initialized.");
            Check(settings.Get("UnknownPreference") == "a|b" && settings.Get("ConfigReference.test") == reference,
                "Unknown preference or reference data lost.");
            var lines = File.ReadAllLines(path);
            Check(lines.Count(line => line.StartsWith("EmptySpacePercent|", StringComparison.Ordinal)) == 1 &&
                lines.Contains("# Duplicate (inactive): EmptySpacePercent|40") && lines.Contains("# User comment"),
                "Duplicate values or comments were not safely migrated.");
            Check(Array.IndexOf(lines, "[Installation]") < Array.IndexOf(lines, "[Galaxy Parameters]") &&
                Array.IndexOf(lines, "[Galaxy Parameters]") < Array.IndexOf(lines, "EmptySpacePercent|25") &&
                Array.IndexOf(lines, "[Configuration References]") < Array.IndexOf(lines, "ConfigReference.test|" + reference) &&
                lines.Last() == "ConfigReference.test|" + reference, "Settings sections or reference placement incorrect.");
            string migrated = File.ReadAllText(path);
            preferences.Initialize();
            Check(File.ReadAllText(path) == migrated, "Settings migration is not idempotent.");
            var edits = new Dictionary<string, string>
            {
                { "EmptySpacePercent", "35" }, { "XenonPercent", "8" }, { "FogPercent", "75" },
                { "ClusteredVoids", "1" }, { "ClusteredXenon", "1" }, { "LimitedEnclaves", "1" }, { "UseParticles", "1" },
                { "GalaxyStart", "Chaotic" }, { "GalaxyExpansion", "Advanced" }, { "SectorStatModifier", "Saboteur" },
                { "ArgonSpread", "-50" }, { "BoronSpread", "50" }, { "SplitSpread", "-5" },
                { "ParanidSpread", "5" }, { "TeladiSpread", "10" }, { "TerranSpread", "-10" },
                { "GalaxySize", "Small" }, { "GateDensity", "Low" }, { "MapType", "Rectangular" }, { "MusicSelection", "Custom" }
            };
            foreach (var pair in edits) preferences.Set(pair.Key, pair.Value);
            var reopened = new GenerationPreferences(new ApplicationSettings(path));
            Check(edits.All(pair => reopened.Get(pair.Key) == pair.Value), "Generation preferences did not round-trip.");
            Check(GenerationPreferences.Normalize("XenonPercent", "50") == "3" &&
                GenerationPreferences.Normalize("EmptySpacePercent", "0") == "15" &&
                GenerationPreferences.Normalize("FogPercent", "101") == "0" &&
                GenerationPreferences.Normalize("ArgonSpread", "51") == "0" &&
                GenerationPreferences.Normalize("ClusteredVoids", "2") == "0" &&
                GenerationPreferences.Normalize("GalaxySize", "unknown") == "Large" &&
                GenerationPreferences.Normalize("MusicSelection", "") == "Litcube", "Invalid preference accepted.");
            reopened.Reset();
            var fresh = new GenerationPreferences(new ApplicationSettings(Path.Combine(folder, "FreshSettings.txt")));
            fresh.Initialize();
            Check(edits.Keys.All(key => reopened.Get(key) == fresh.Get(key)), "Generation reset did not restore all defaults.");
            Check(settings.Get("Theme") == "Dark" && settings.Get("UiLanguage") == "07" &&
                settings.Get("ShowRaceRelations") == "1" && settings.Get("ShowStats") == "0" &&
                settings.Get("X3Root") == "D:\\Games\\X3" && settings.Get("X3Save") == "D:\\Saves" &&
                settings.Get("X3Music") == "D:\\Music" && settings.Get("FirstRun") == "Done" &&
                settings.Get("UnknownPreference") == "a|b" && settings.Get("ConfigReference.test") == reference,
                "Generation reset modified non-generation settings.");
        }

        private static void TestReferences(string folder)
        {
            string root = Path.Combine(folder, "references");
            string install = Path.Combine(root, "installation");
            string other = Path.Combine(root, "other-installation");
            Directory.CreateDirectory(install);
            Directory.CreateDirectory(other);
            string path = ConfigResourceLanguages.FilePath(install, "9972", "49");
            string referencePath = Path.Combine(root, "reference.xml");
            string text = "<language id=\"49\"><page id=\"9972\">\n" +
                "<!-- Abschnitt -->\n<t id=\"1\">9</t> <!-- Beschreibung [default:2] -->\n" +
                "<t id=\"2\">9</t> <!-- Beschreibung [default:3] [default:4] -->\n" +
                "<t id=\"3\">9</t> <!-- (default: 1) [default:broken] -->\n" +
                "<t id=\"4\">9</t> <!-- Beschreibung [default:2147483648] -->\n" +
                "<t id=\"5\">9</t> <!-- Beschreibung [default:'1'] -->\n" +
                "<t id=\"6\">9</t> <!-- Beschreibung [default:-2] -->\n" +
                "</page></language>";
            File.WriteAllText(path, text);
            File.WriteAllText(referencePath, text.Replace(">9</t>", ">2</t>"));
            var original = new GameConfigFile(path, "9972");
            var reference = new GameConfigFile(referencePath, "9972");
            Check(original.Entries.Select(e => ConfigDefaultResolver.FromDescription(original, e))
                .SequenceEqual(new[] { "2", null, null, null, null, "-2" }), "Language-neutral default validation failed.");
            string extPath = ConfigResourceLanguages.FilePath(install, "9973", "049");
            File.WriteAllText(extPath, "<language id=\"49\"><page id=\"9973\">" +
                "<t id=\"71\">ALT</t> <!-- Flottenpräfix [default:' L '] -->" +
                "</page></language>");
            var ext = new GameConfigFile(extPath, "9973");
            Check(ConfigDefaultResolver.FromDescription(ext, ext.Entries.Single()) == " L ", "Language-neutral string whitespace lost.");
            string settingsPath = Path.Combine(root, "Settings.txt");
            var settings = new ApplicationSettings(settingsPath);
            var store = new ConfigReferenceStore(settings);
            store.Clear(original); // No prior reference or settings file.
            Check(!File.Exists(settingsPath), "Clearing an absent reference created a settings file.");
            File.WriteAllLines(settingsPath, new[] { "X3RootBackup|other", "X3Root|test path", "UiLanguage|44", "ShowStats|1", "FirstRun|" });
            Check(settings.Get("X3Root") == "test path" && settings.Get("X3") == null && settings.Get("FirstRun") == "", "Settings key matching or empty value failed.");
            Check(!settings.Set("Missing", "1", requireExisting: true), "Unexpected missing preference creation.");
            settings.Ensure("X3Root", "not this value");
            settings.Ensure("NewPreference", "a|b");
            Check(settings.Get("X3Root") == "test path" && settings.Get("NewPreference") == "a|b", "Preference ensure or value preservation failed.");
            store.Remember(original, reference);
            var reopenedSettings = new ApplicationSettings(settingsPath);
            var reopenedStore = new ConfigReferenceStore(reopenedSettings);
            Check(reopenedSettings.Get("UiLanguage") == "44" && reopenedSettings.Get("ShowStats") == "1", "Remembering a reference changed ordinary settings.");
            reopenedSettings.Set("UiLanguage", "07");
            Check(reopenedStore.Read(original) != null, "Ordinary preference save erased a reference.");
            var record = reopenedStore.Read(original);
            Check(record != null && ConfigReferenceStore.Matches(record, original, reference), "Remembered reference failed to round-trip.");
            File.WriteAllText(path, text.Replace(">9</t>", ">8</t>"));
            var edited = new GameConfigFile(path, "9972");
            Check(original.ContentFingerprint != edited.ContentFingerprint && ConfigReferenceStore.Matches(record, edited, reference), "Ordinary value edits invalidated the reference.");
            File.WriteAllText(path, text.Replace("[default:2]", "[default:5]"));
            Check(!ConfigReferenceStore.Matches(record, new GameConfigFile(path, "9972"), reference), "Changed default not detected.");
            File.WriteAllText(path, text.Replace("id=\"6\"", "id=\"7\""));
            Check(!ConfigReferenceStore.Matches(record, new GameConfigFile(path, "9972"), reference), "Changed setting ID not detected.");
            File.WriteAllText(path, text.Replace("Abschnitt", "Neue Gruppe"));
            Check(!ConfigReferenceStore.Matches(record, new GameConfigFile(path, "9972"), reference), "Changed section not detected.");
            File.WriteAllText(referencePath, text.Replace(">9</t>", ">3</t>"));
            Check(!ConfigReferenceStore.Matches(record, original, new GameConfigFile(referencePath, "9972")), "Changed reference not detected.");
            string otherPath = ConfigResourceLanguages.FilePath(other, "9972", "49");
            File.WriteAllText(otherPath, text);
            string anotherLanguage = ConfigResourceLanguages.FilePath(install, "9972", "81");
            File.WriteAllText(anotherLanguage, text.Replace("id=\"49\"", "id=\"81\""));
            Check(reopenedStore.Read(new GameConfigFile(otherPath, "9972")) == null &&
                reopenedStore.Read(new GameConfigFile(anotherLanguage, "9972")) == null && reopenedStore.Read(ext) == null,
                "Reference leaked across installations, languages or pages.");
            File.WriteAllText(Path.Combine(install, "9973-L123.xml"), "");
            File.WriteAllText(Path.Combine(install, "9972-L044.xml.bak"), "");
            File.WriteAllText(Path.Combine(install, "9970-L044.xml"), "");
            Check(ConfigResourceLanguages.Discover(install).SequenceEqual(new[] { "049", "081", "123" }), "Language discovery failed.");
            Check(ConfigResourceLanguages.Normalize("07") == "007" && ConfigResourceLanguages.Normalize("123") == "123" &&
                ConfigResourceLanguages.Normalize("../") == null, "Resource language normalization failed.");
            // Refreshing a record replaces the previous record; clearing does not affect configuration files.
            var updated = new GameConfigFile(referencePath, "9972");
            reopenedStore.Remember(original, updated);
            Check(ConfigReferenceStore.Matches(reopenedStore.Read(original), original, updated), "Reference reconfirmation failed.");
            // Invalid persisted metadata must not be treated as a valid remembered reference.
            string extReferencePath = Path.Combine(root, "extension-reference.xml");
            File.Copy(extPath, extReferencePath);
            var extReference = new GameConfigFile(extReferencePath, "9973");
            reopenedStore.Remember(ext, extReference);
            Check(ConfigReferenceStore.Matches(reopenedStore.Read(ext), ext, extReference), "Second reference failed to persist.");
            Check(ConfigReferenceStore.Matches(reopenedStore.Read(original), original, updated), "Second reference overwrote first reference.");
            reopenedSettings.Set(ConfigReferenceStore.RecordKey(original), "<reference schema=\"1\" />");
            bool rejected = false;
            try { reopenedStore.Read(original); } catch (InvalidDataException) { rejected = true; }
            Check(rejected, "Malformed reference metadata accepted.");
            reopenedStore.Clear(original);
            Check(reopenedStore.Read(original) == null && File.Exists(path) && File.Exists(referencePath), "Forgetting a reference deleted the wrong file.");
            Check(reopenedStore.Read(ext) != null && reopenedSettings.Get("UiLanguage") == "07" &&
                reopenedSettings.Get("X3RootBackup") == "other" && reopenedSettings.Get("X3Root") == "test path" &&
                reopenedSettings.Get("NewPreference") == "a|b", "Forgetting a reference altered unrelated settings.");
            Check(!Directory.GetFiles(root, "*.tmp").Any(), "Preference save left temporary files.");
        }

        private static void TestCoordinatedSave(string folder)
        {
            string transactionFolder = Path.Combine(folder, "transaction");
            Directory.CreateDirectory(transactionFolder);
            string a = Path.Combine(transactionFolder, "9972.xml");
            string b = Path.Combine(transactionFolder, "9973.xml");
            string aOriginal = "<language><page id=\"9972\"><t id=\"1\">1</t></page></language>";
            string bOriginal = "<language><page id=\"9973\"><t id=\"71\"> L </t><t id=\"128\">8</t></page></language>";
            File.WriteAllText(a, aOriginal);
            File.WriteAllText(b, bOriginal);
            var first = new GameConfigFile(a, "9972");
            var second = new GameConfigFile(b, "9973");
            var firstValues = new Dictionary<string, string> { { "1", "2" } };
            var secondValues = new Dictionary<string, string> { { "71", " X " }, { "128", "10" } };
            var changes = new[]
            {
                new KeyValuePair<GameConfigFile, Dictionary<string, string>>(first, firstValues),
                new KeyValuePair<GameConfigFile, Dictionary<string, string>>(second, secondValues)
            };
            secondValues["128"] = "invalid";
            bool refused = false;
            try { GameConfigFile.SaveAll(changes); } catch (InvalidDataException) { refused = true; }
            Check(refused && File.ReadAllText(a) == aOriginal && File.ReadAllText(b) == bOriginal,
                "Invalid second page caused a partial save.");
            secondValues["128"] = "10";
            File.WriteAllText(b, bOriginal + "<!-- external change -->");
            refused = false;
            try { GameConfigFile.SaveAll(changes); } catch (IOException) { refused = true; }
            Check(refused && File.ReadAllText(a) == aOriginal && File.ReadAllText(b).EndsWith("<!-- external change -->"),
                "Stale second page caused a partial save or overwrote an external change.");
            File.WriteAllText(b, bOriginal);
            int writes = 0;
            refused = false;
            try
            {
                GameConfigFile.SaveAll(changes, (temp, target, backup) =>
                {
                    if (++writes == 2) throw new IOException("Injected second-file failure.");
                    File.Replace(temp, target, backup);
                });
            }
            catch (IOException) { refused = true; }
            Check(refused && writes == 2 && File.ReadAllText(a) == aOriginal && File.ReadAllText(b) == bOriginal,
                "First page was not rolled back after second-file failure.");
            Check(Directory.GetFiles(transactionFolder, "*.bak").Any(path => File.ReadAllText(path) == aOriginal),
                "Rollback did not retain the first page's backup.");
            // Also simulate an error reported after the second replacement has actually occurred.
            writes = 0;
            refused = false;
            try
            {
                GameConfigFile.SaveAll(changes, (temp, target, backup) =>
                {
                    File.Replace(temp, target, backup);
                    if (++writes == 2) throw new IOException("Injected post-replacement failure.");
                });
            }
            catch (IOException) { refused = true; }
            Check(refused && writes == 2 && File.ReadAllText(a) == aOriginal && File.ReadAllText(b) == bOriginal,
                "Both pages must be rolled back when the second replacement reports a late failure.");
            GameConfigFile.SaveAll(changes);
            Check(File.ReadAllText(a) == aOriginal.Replace(">1</t>", ">2</t>"), "First page not committed.");
            Check(File.ReadAllText(b) == bOriginal.Replace("> L </t>", "> X </t>").Replace(">8</t>", ">10</t>"),
                "Second page not committed or prefix spaces lost.");
            Check(Directory.GetFiles(transactionFolder, "*.bak").Any(path => File.ReadAllText(path) == bOriginal),
                "Second page backup missing.");
            Check(Directory.GetFiles(transactionFolder, "*.tmp").Length == 0, "Temporary transaction files were not cleaned up.");
        }
    }
}
