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
                    }
                }
                TestCoordinatedSave(folder);
                Console.WriteLine("Configuration default, backup and coordinated save tests passed.");
            }
            finally { Directory.Delete(folder, true); }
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
