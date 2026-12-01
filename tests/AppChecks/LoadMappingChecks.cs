using RunCat365;

namespace AppChecks
{
    internal static class LoadMappingChecks
    {
        internal static void Run()
        {
            var frameCases = new (float Load, int FrameCount, int Expected)[]
            {
                (0f, 4, 0),
                (24.9f, 4, 0),
                (25f, 4, 1),
                (99.9f, 4, 3),
                (100f, 4, 3),
                (-5f, 4, 0),
                (150f, 4, 3),
                (50f, 0, 0),
                (50f, 1, 0),
                (float.NaN, 4, 0),
                (float.PositiveInfinity, 4, 3),
            };
            foreach (var (load, frameCount, expected) in frameCases)
            {
                Check.Equal(
                    expected,
                    StillSetRepository.LoadToFrameIndex(load, frameCount),
                    $"LoadToFrameIndex({load}, {frameCount})"
                );
            }

            var tintCases = new (float Load, int Expected)[]
            {
                (0f, 0),
                (6.24f, 0),
                (6.25f, 1),
                (50f, 8),
                (100f, 15),
                (-10f, 0),
                (250f, 15),
                (float.NaN, 0),
                (float.NegativeInfinity, 0),
            };
            foreach (var (load, expected) in tintCases)
            {
                Check.Equal(expected, BitmapExtension.LoadToTintStep(load), $"LoadToTintStep({load})");
            }
            Check.Pass("load mapping", frameCases.Length + tintCases.Length);
        }
    }
}
