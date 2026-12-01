using RunCat365;

namespace AppChecks
{
    internal static class GifSamplingChecks
    {
        internal static void Run()
        {
            var sampleCases = new (int FrameCount, int MaxCount, int[] ExpectedKept)[]
            {
                (10, 4, [0, 3, 6, 9]),
                (10, 1, [0]),
                (5, 5, [0, 1, 2, 3, 4]),
                (3, 16, [0, 1, 2]),
                (31, 30, Enumerable.Range(0, 31).Where(index => index != 29).ToArray()),
            };
            foreach (var (frameCount, maxCount, expectedKept) in sampleCases)
            {
                var frames = Enumerable.Range(0, frameCount)
                    .Select(index => new Bitmap(2, 2) { Tag = index })
                    .ToList();
                var originals = frames.ToList();
                var sampled = GifFrameExtractor.EvenlySample(frames, maxCount);
                try
                {
                    var keptIndexes = sampled.Select(frame => (int)frame.Tag!).ToArray();
                    var context = $"EvenlySample({frameCount}, {maxCount})";
                    Check.Equal(string.Join(",", expectedKept), string.Join(",", keptIndexes), context);
                    foreach (var original in originals)
                    {
                        var kept = expectedKept.Contains((int)original.Tag!);
                        Check.Equal(!kept, IsDisposed(original), $"{context} disposal of frame {original.Tag}");
                    }
                    if (frameCount > maxCount) Check.Equal(0, frames.Count, $"{context} clears the input list");
                }
                finally
                {
                    GifFrameExtractor.DisposeAll(sampled);
                }
            }
            Check.Pass("GIF frame sampling", sampleCases.Length);
        }

        internal static bool IsDisposed(Image image)
        {
            try
            {
                _ = image.Width;
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }
    }
}
