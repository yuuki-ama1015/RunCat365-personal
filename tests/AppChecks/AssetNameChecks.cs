using RunCat365;
using RunCat365.Properties;

namespace AppChecks
{
    internal static class AssetNameChecks
    {
        internal static void Run()
        {
            var validationCases = new (string? Name, string? Expected)[]
            {
                (null, Strings.AssetName_Empty),
                ("", Strings.AssetName_Empty),
                ("   ", Strings.AssetName_Empty),
                (" Cat", Strings.AssetName_LeadingTrailingSpace),
                ("Cat ", Strings.AssetName_LeadingTrailingSpace),
                ("Cat.", Strings.AssetName_TrailingDot),
                ("..", Strings.AssetName_TrailingDot),
                ("Cat/Dog", Strings.AssetName_InvalidChars),
                ("Cat:Dog", Strings.AssetName_InvalidChars),
                ("Cat<Dog", Strings.AssetName_InvalidChars),
                ("Cat?", Strings.AssetName_InvalidChars),
                ("CON", Strings.AssetName_Reserved),
                ("con.png", Strings.AssetName_Reserved),
                ("COM1", Strings.AssetName_Reserved),
                ("lpt9 .x", Strings.AssetName_Reserved),
                ("CONSOLE", null),
                ("Cat 2", null),
                ("猫ランナー", null),
                ("v1.2", null),
            };
            foreach (var (name, expected) in validationCases)
            {
                Check.Equal(expected, AssetNameValidator.Validate(name), $"Validate({name ?? "null"})");
                Check.Equal(expected is null, AssetNameValidator.IsValid(name), $"IsValid({name ?? "null"})");
            }

            var basePath = Path.Combine(Path.GetTempPath(), "RunCat365AppChecks", "Assets");
            var directoryCases = new (string Name, string? Expected)[]
            {
                ("cat", Path.Combine(basePath, "cat")),
                ("cat 2", Path.Combine(basePath, "cat 2")),
                ("", null),
                (" ", null),
                (".", null),
                ("..", null),
                (@"..\escape", null),
                (@"nested\child", null),
                (@"C:\elsewhere", null),
            };
            foreach (var (name, expected) in directoryCases)
            {
                Check.Equal(
                    expected,
                    AssetNameValidator.ResolveChildDirectory(basePath, name),
                    $"ResolveChildDirectory({name})"
                );
            }
            Check.Pass("asset names", validationCases.Length + directoryCases.Length);
        }
    }
}
