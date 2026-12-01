namespace AppChecks
{
    internal static class Check
    {
        internal static void That(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        internal static void Equal<T>(T expected, T actual, string context)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException($"{context}: expected {Describe(expected)}, got {Describe(actual)}");
            }
        }

        internal static void Pass(string name, int caseCount)
        {
            Console.WriteLine($"PASS: {name} ({caseCount} cases).");
        }

        private static string Describe<T>(T value)
        {
            return value is null ? "(null)" : $"'{value}'";
        }
    }
}
