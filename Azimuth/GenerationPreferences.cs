using System;
using System.Collections.Generic;
using System.Globalization;

namespace Azimuth
{
    // Application-level defaults for future sessions, not the current galaxy sidecar.
    internal sealed class GenerationPreferences
    {
        private readonly ApplicationSettings settings;
        private static readonly Dictionary<string, string> Defaults = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "EmptySpacePercent", "15" }, { "XenonPercent", "3" }, { "FogPercent", "0" },
            { "ClusteredVoids", "0" }, { "ClusteredXenon", "0" }, { "LimitedEnclaves", "0" }, { "UseParticles", "0" },
            { "GalaxyStart", "Standard" }, { "GalaxyExpansion", "Average" }, { "SectorStatModifier", "Normal" },
            { "ArgonSpread", "0" }, { "BoronSpread", "0" }, { "SplitSpread", "0" },
            { "ParanidSpread", "0" }, { "TeladiSpread", "0" }, { "TerranSpread", "0" },
            { "GalaxySize", "Large" }, { "GateDensity", "High" }, { "MapType", "Square" }, { "MusicSelection", "Litcube" }
        };
        private static readonly Dictionary<string, string[]> Choices = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            { "GalaxyStart", new[] { "Standard", "Peaceful", "Chaotic" } },
            { "GalaxyExpansion", new[] { "Origin", "Early", "Average", "Advanced" } },
            { "SectorStatModifier", new[] { "Normal", "ExtraStats", "Saboteur" } },
            { "GalaxySize", new[] { "Small", "Medium", "Large" } },
            { "GateDensity", new[] { "Low", "High" } }, { "MapType", new[] { "Square", "Rectangular" } },
            { "MusicSelection", new[] { "Basic", "Litcube", "All", "Custom" } }
        };

        internal GenerationPreferences(ApplicationSettings settings) { this.settings = settings; }

        internal void Initialize(string uiLanguage = "44")
        {
            var defaults = new Dictionary<string, string>(Defaults, StringComparer.Ordinal)
            {
                { "X3Root", "" }, { "X3Save", "" }, { "X3Music", "" }, { "FirstRun", "" },
                { "UiLanguage", uiLanguage == "07" ? "07" : "44" }, { "Theme", "Light" },
                { "ShowMap", "1" }, { "ShowTerran", "1" }, { "ShowStats", "1" },
                { "ShowNames", "0" }, { "ShowRaceRelations", "0" }
            };
            settings.EnsureAll(defaults);
        }

        internal string Get(string key) => Normalize(key, settings.Get(key));
        internal int GetInt(string key) => int.Parse(Get(key), CultureInfo.InvariantCulture);
        internal bool GetBool(string key) => Get(key) == "1";
        internal void Set(string key, string value) => settings.Set(key, Normalize(key, value));
        internal void Reset() => settings.SetAll(Defaults);

        internal static string Normalize(string key, string value)
        {
            string fallback = Defaults[key];
            if (Choices.TryGetValue(key, out string[] allowed))
                return Array.IndexOf(allowed, value) >= 0 ? value : fallback;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                return fallback;
            bool valid;
            switch (key)
            {
                case "EmptySpacePercent": valid = number >= 15 && number <= 50; break;
                case "XenonPercent": valid = number >= 3 && number <= 10; break;
                case "FogPercent": valid = number >= 0 && number <= 100 && number % 25 == 0; break;
                default:
                    valid = key.EndsWith("Spread", StringComparison.Ordinal)
                        ? number >= -50 && number <= 50 : number == 0 || number == 1;
                    break;
            }
            return valid ? number.ToString(CultureInfo.InvariantCulture) : fallback;
        }
    }
}
