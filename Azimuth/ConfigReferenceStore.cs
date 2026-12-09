using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace Azimuth
{
    // Each installed file has a separate record. The path includes installation, page and resource language.
    internal sealed class ConfigReferenceStore
    {
        private readonly ApplicationSettings settings;

        internal ConfigReferenceStore(ApplicationSettings settings)
        {
            this.settings = settings;
        }

        internal static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        private static string Scope(GameConfigFile file) => Path.GetFullPath(file.PathName).ToUpperInvariant();

        internal static string RecordKey(GameConfigFile file) => "ConfigReference." +
            Hash(Encoding.UTF8.GetBytes(Scope(file)));

        internal XElement Read(GameConfigFile file)
        {
            string value = settings.Get(RecordKey(file));
            if (value == null) return null;
            var record = XElement.Parse(value);
            if (record.Name != "reference" || (string)record.Attribute("schema") != "1" ||
                (string)record.Attribute("scope") != Scope(file) ||
                string.IsNullOrWhiteSpace((string)record.Attribute("path")) ||
                string.IsNullOrWhiteSpace((string)record.Attribute("checksum")) ||
                string.IsNullOrWhiteSpace((string)record.Attribute("definition")))
                throw new InvalidDataException(X3Utils.Ui("Config.ReferenceRecordInvalid"));
            return record;
        }

        internal static bool Matches(XElement record, GameConfigFile installed, GameConfigFile reference)
        {
            return string.Equals((string)record.Attribute("path"), Path.GetFullPath(reference.PathName), StringComparison.OrdinalIgnoreCase) &&
                (string)record.Attribute("checksum") == reference.ContentFingerprint &&
                (string)record.Attribute("definition") == installed.DefinitionFingerprint;
        }

        internal void Remember(GameConfigFile installed, GameConfigFile reference)
        {
            var record = new XElement("reference", new XAttribute("schema", "1"),
                new XAttribute("scope", Scope(installed)), new XAttribute("path", Path.GetFullPath(reference.PathName)),
                new XAttribute("checksum", reference.ContentFingerprint),
                new XAttribute("definition", installed.DefinitionFingerprint));
            settings.Set(RecordKey(installed), record.ToString(SaveOptions.DisableFormatting));
        }

        internal void Clear(GameConfigFile file)
        {
            settings.Remove(RecordKey(file));
        }
    }
}
