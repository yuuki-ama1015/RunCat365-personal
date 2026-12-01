using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using RunCat365.Properties;

namespace AppChecks
{
    internal static partial class LocalizationChecks
    {
        private static readonly string[] Locales = ["de", "es", "fr", "ja", "ko", "zh-CN", "zh-TW"];

        internal static void Run()
        {
            var neutral = ReadStrings(CultureInfo.InvariantCulture);
            Check.That(neutral.Count > 0, "neutral resources are readable");

            foreach (var locale in Locales)
            {
                var localized = ReadStrings(CultureInfo.GetCultureInfo(locale));
                var missing = neutral.Keys.Except(localized.Keys).Order().ToList();
                var extra = localized.Keys.Except(neutral.Keys).Order().ToList();
                Check.That(missing.Count == 0, $"{locale} is missing: {string.Join(", ", missing)}");
                Check.That(extra.Count == 0, $"{locale} has unknown keys: {string.Join(", ", extra)}");

                foreach (var (key, englishValue) in neutral)
                {
                    var expected = string.Join(",", Placeholders(englishValue));
                    var actual = string.Join(",", Placeholders(localized[key]));
                    Check.Equal(expected, actual, $"{locale}/{key} placeholders");
                }
            }
            Check.Pass("localization", Locales.Length);
        }

        private static Dictionary<string, string> ReadStrings(CultureInfo culture)
        {
            var resourceSet = Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
            Check.That(resourceSet is not null, $"resources for '{culture.Name}' are available");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (DictionaryEntry entry in resourceSet!)
            {
                if (entry.Value is string text) values[(string)entry.Key] = text;
            }
            return values;
        }

        private static IEnumerable<string> Placeholders(string text)
        {
            return PlaceholderPattern().Matches(text)
                .Select(match => match.Groups[1].Value)
                .Distinct()
                .Order();
        }

        [GeneratedRegex(@"\{(\d+)[^}]*\}")]
        private static partial Regex PlaceholderPattern();
    }
}
