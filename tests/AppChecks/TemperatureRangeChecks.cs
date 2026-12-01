using RunCat365;

namespace AppChecks
{
    internal static class TemperatureRangeChecks
    {
        internal static void Run()
        {
            var rangeCases = new (int Idle, int Full, int ExpectedIdle, int ExpectedFull)[]
            {
                (40, 95, 40, 95),
                (50, 52, 50, 55),
                (90, 60, 90, 95),
                (-20, 300, 0, 120),
                (119, 119, 115, 120),
                (0, 0, 0, 5),
            };
            foreach (var (idle, full, expectedIdle, expectedFull) in rangeCases)
            {
                var range = TemperatureRange.Create(idle, full);
                Check.Equal(expectedIdle, range.IdleCelsius, $"Create({idle}, {full}) idle");
                Check.Equal(expectedFull, range.FullCelsius, $"Create({idle}, {full}) full");
            }

            var loadCases = new (int Idle, int Full, float Celsius, float ExpectedLoad)[]
            {
                (40, 95, 40f, 0f),
                (40, 95, 95f, 100f),
                (40, 95, 20f, 0f),
                (40, 95, 120f, 100f),
                (40, 95, 67.5f, 50f),
                (50, 70, 55f, 25f),
                (30, 35, 34f, 80f),
            };
            foreach (var (idle, full, celsius, expectedLoad) in loadCases)
            {
                var actualLoad = TemperatureRange.Create(idle, full).ToLoad(celsius);
                Check.That(
                    Math.Abs(actualLoad - expectedLoad) <= 0.01f,
                    $"{idle}..{full} at {celsius}C: expected load {expectedLoad}, got {actualLoad}"
                );
            }

            var defaultRange = TemperatureRange.Default;
            Check.Equal(TemperatureRange.DefaultIdleCelsius, defaultRange.IdleCelsius, "default idle");
            Check.Equal(TemperatureRange.DefaultFullCelsius, defaultRange.FullCelsius, "default full");
            Check.Pass("temperature range", rangeCases.Length + loadCases.Length + 2);
        }
    }
}
