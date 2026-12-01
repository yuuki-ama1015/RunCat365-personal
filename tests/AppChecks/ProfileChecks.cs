using System.Reflection;
using System.Text.Json;
using RunCat365;

namespace AppChecks
{
    internal static class ProfileChecks
    {
        private const string StoredProfilesJson = """
            [null, {"name": null}, {"name": "  "}, {"name": "broken", "frameFileNames": null}, {}, {"name": "ok", "frameFileNames": ["frame_0.png"]}]
            """;

        internal static void Run()
        {
            CheckFilter<CustomRunnerProfile>(typeof(CustomRunnerRepository), profile => profile.Name);
            CheckFilter<StillSetProfile>(typeof(StillSetRepository), profile => profile.Name);
            Check.Pass("profile loading", 2);
        }

        private static void CheckFilter<TProfile>(Type repositoryType, Func<TProfile, string> getName)
            where TProfile : class
        {
            var isUsable = repositoryType.GetMethod("IsUsableProfile", BindingFlags.NonPublic | BindingFlags.Static)!;
            var stored = JsonSerializer.Deserialize<List<TProfile?>>(StoredProfilesJson)!;
            var usableNames = stored
                .Where(profile => (bool)isUsable.Invoke(null, [profile])!)
                .Select(profile => getName(profile!))
                .ToList();
            Check.Equal("ok", string.Join(",", usableNames), $"{repositoryType.Name} usable profiles");
        }
    }
}
