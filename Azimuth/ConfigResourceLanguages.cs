using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Azimuth
{
    // Resource language codes are discovered from installed files, not from UI translation catalogs.
    internal static class ConfigResourceLanguages
    {
        internal static string Normalize(string code)
        {
            if (code == null || !Regex.IsMatch(code, @"\A[0-9]{1,3}\z")) return null;
            return int.Parse(code, CultureInfo.InvariantCulture).ToString("D3", CultureInfo.InvariantCulture);
        }

        internal static string[] Discover(string folder)
        {
            if (!Directory.Exists(folder)) return new string[0];
            return Directory.EnumerateFiles(folder, "*.xml")
                .Select(path => Regex.Match(Path.GetFileName(path), @"\A997[23]-L([0-9]{3})\.xml\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                .Where(match => match.Success).Select(match => match.Groups[1].Value)
                .Distinct(StringComparer.Ordinal).OrderBy(code => code, StringComparer.Ordinal).ToArray();
        }

        // These are optional section labels, not authoritative default references.
        internal static string[] SectionReferencePaths(string folder, string page, string code)
        {
            string normalized = Normalize(code);
            if (normalized == null) normalized = "044";
            return new[] { normalized, "044" }.Distinct(StringComparer.Ordinal)
                .Select(language => FilePath(folder, page, language)).Where(File.Exists).ToArray();
        }

        internal static string FilePath(string folder, string page, string code)
        {
            string normalized = Normalize(code);
            if (normalized == null) throw new ArgumentException(nameof(code));
            return Path.Combine(folder, page + "-L" + normalized + ".xml");
        }
    }
}
