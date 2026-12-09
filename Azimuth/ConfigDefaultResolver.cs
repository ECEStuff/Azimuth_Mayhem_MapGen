using System;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Azimuth
{
    // Resolve only explicitly declared, unqualified defaults. Never infer a default from the current value.
    internal static class ConfigDefaultResolver
    {
        private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        internal static string FromDescription(GameConfigFile file, XElement entry)
        {
            string text = GameConfigFile.Description(entry);
            // A terminal language-neutral marker is authoritative.
			// Malformed or repeated markers fail closed instead of silently falling back to legacy prose.
            int markers = Regex.Matches(text, @"\[\s*default\b", Options).Count;
            if (markers != 0)
            {
                if (markers != 1) return null;
                Match marker = Regex.Match(text,
                    @"\[default:\s*(?:([+-]?[0-9]+)|'([^'\r\n]*)')\s*\]\s*$", Options);
                if (!marker.Success) return null;
                bool quoted = marker.Groups[2].Success;
                if (quoted && !(file.Page == "9973" && GameConfigFile.Id(entry) == "71")) return null;
                return Validated(file, entry, quoted ? marker.Groups[2].Value : marker.Groups[1].Value);
            }
            // Count declarations, not ordinary prose such as "Default import threshold".
            // Still reject multiple edition/version defaults rather than choosing one automatically.
            if (Regex.Matches(text, @"\bdefault(?:\s*:|\s+(?=[+-]?[0-9]+\b|'))", Options).Count != 1)
                return null;

            Match number = Regex.Match(text,
                @"\(\s*default\s*:?\s*([+-]?[0-9]+)\s*(?:[,;]\s*(?:enable|disable)\s+with\s+[01]\s*)?\)\s*$", Options);
            string value = number.Success ? number.Groups[1].Value : null;

            // The fleet commander prefix is the one string-valued configuration entry.
            // Preserve whitespace inside quotes, including the leading space used for sorting.
            if (value == null && file.Page == "9973" && GameConfigFile.Id(entry) == "71")
            {
                Match quoted = Regex.Match(text,
                    @"\(\s*default\s*:?\s*'([^'\r\n]*)'\s*\)\s*$", Options);
                // Also accept the existing legacy prefix comment in unmodified installations.
                if (!quoted.Success)
                    quoted = Regex.Match(text,
                        @"\(\s*default\s+'([^'\r\n]*)'\.\s*The leading space sorts commanders on top in the sector view ship list\.\s*Disable prefix with '0'\s*\)\s*$", Options);
                if (quoted.Success) value = quoted.Groups[1].Value;
            }

            return Validated(file, entry, value);
        }

        private static string Validated(GameConfigFile file, XElement entry, string value)
        {
            // Qualified defaults, ranges and other unsupported prose remain unknown.
            if (value == null) return null;
            try { file.Validate(entry, value); }
            catch (Exception ex) when (ex is System.IO.InvalidDataException || ex is System.Xml.XmlException)
            { return null; }
            return value;
        }
    }
}
