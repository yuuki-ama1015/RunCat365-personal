using RunCat365;

namespace AppChecks
{
    internal static class StartupCommandChecks
    {
        internal static void Run()
        {
            const string currentExecutable = @"C:\Apps\RunCat\RunCat 365.exe";
            const string otherExecutable = @"C:\Old\RunCat 365.exe";
            const string quotedCurrentExecutable = "\"" + currentExecutable + "\"";
            const string quotedOtherExecutable = "\"" + otherExecutable + "\"";

            Check.Equal(quotedCurrentExecutable, StartupCommand.ForExecutable(currentExecutable), "ForExecutable");

            var cases = new (string Registered, bool OtherExists, string? Expected)[]
            {
                (quotedCurrentExecutable, false, null),
                (currentExecutable, false, quotedCurrentExecutable),
                (currentExecutable.ToUpperInvariant(), false, quotedCurrentExecutable),
                (otherExecutable, false, quotedCurrentExecutable),
                (quotedOtherExecutable, false, quotedCurrentExecutable),
                (otherExecutable, true, null),
                (quotedOtherExecutable, true, null),
                (quotedOtherExecutable + " --minimized", false, null),
                ("\"" + otherExecutable, false, null),
            };
            foreach (var (registered, otherExists, expected) in cases)
            {
                var replacement = StartupCommand.ResolveReplacement(
                    registered,
                    currentExecutable,
                    path => otherExists && path == otherExecutable
                );
                Check.Equal(expected, replacement, $"replacement for {registered} (other exists: {otherExists})");
            }
            Check.Pass("startup command", cases.Length + 1);
        }
    }
}
