using System.Reflection;
using RunCat365;

namespace AppChecks
{
    internal static class TrayIndicatorChecks
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        internal static void Run()
        {
            using var menu = new ContextMenuStrip();
            using var indicator = new TrayIndicator(SpeedSource.CPU, menu);
            var currentField = typeof(TrayIndicator).GetField("current", PrivateInstance)!;
            var stillFrameIndexField = typeof(TrayIndicator).GetField("stillFrameIndex", PrivateInstance)!;
            var sourceFramesField = typeof(TrayIndicator).GetField("sourceFrames", PrivateInstance)!;
            var advanceFrame = typeof(TrayIndicator).GetMethod("AdvanceFrame", PrivateInstance)!;
            int NextFrame() => (int)currentField.GetValue(indicator)!;

            indicator.SetIcons(Theme.Light, Theme.Light, Runner.Cat);
            var builtInFrames = ((List<Bitmap>)sourceFramesField.GetValue(indicator)!).ToList();
            Check.That(builtInFrames.Count > 1, "built-in runner frames are loaded");
            Check.That(!indicator.HasActiveCustomIcons, "built-in runner is not reported as custom");

            var customFrames = CreateFrames(4);
            try
            {
                indicator.SetCustomIcons(customFrames, Theme.Light, Theme.Light);
                Check.That(
                    builtInFrames.All(GifSamplingChecks.IsDisposed),
                    "built-in runner frames are disposed when replaced"
                );
                Check.That(indicator.HasActiveCustomIcons, "custom runner is reported as custom");
                Check.Equal(1, NextFrame(), "next frame after loading a runner");

                advanceFrame.Invoke(indicator, null);
                advanceFrame.Invoke(indicator, null);
                Check.Equal(3, NextFrame(), "next frame after two animation ticks");

                indicator.SetLoadTintStep(5, 80);
                Check.Equal(3, NextFrame(), "next frame after a tint step change");
                indicator.SetLoadTintStrength(40);
                Check.Equal(3, NextFrame(), "next frame after a tint strength change");
                indicator.SetLoadTintStep(null);
                Check.Equal(3, NextFrame(), "next frame after clearing the tint");
                indicator.RecolorActiveCustomIcons(Theme.Dark, Theme.System);
                Check.Equal(3, NextFrame(), "next frame after a theme change");

                advanceFrame.Invoke(indicator, null);
                Check.Equal(0, NextFrame(), "animation wraps around");

                indicator.SetCustomIcons(customFrames, Theme.Light, Theme.Light);
                Check.Equal(1, NextFrame(), "loading a runner restarts the animation");
            }
            finally
            {
                foreach (var frame in customFrames) frame.Dispose();
            }

            var stillFrames = CreateFrames(3);
            try
            {
                indicator.SetStillIcons(stillFrames, Theme.Light, Theme.Light);
                Check.That(indicator.IsStillMode, "still set switches to still mode");
                Check.Equal(3, indicator.StillFrameCount, "still frame count");
                indicator.SetStillFrameIndex(2);
                Check.Equal(2, (int)stillFrameIndexField.GetValue(indicator)!, "still frame index");
                indicator.SetStillFrameIndex(10);
                Check.Equal(2, (int)stillFrameIndexField.GetValue(indicator)!, "still frame index is clamped");
                indicator.SetLoadTintStep(15);
                Check.Equal(3, indicator.StillFrameCount, "tint does not rebuild still frames");
            }
            finally
            {
                foreach (var frame in stillFrames) frame.Dispose();
            }

            indicator.SetIcons(Theme.Light, Theme.Light, Runner.Parrot);
            Check.That(!indicator.IsStillMode, "built-in runner leaves still mode");
            Check.Equal(0, indicator.StillFrameCount, "still frame count outside still mode");
            Check.Pass("tray indicator", 17);
        }

        private static List<Bitmap> CreateFrames(int count)
        {
            return Enumerable.Range(0, count).Select(_ => new Bitmap(16, 16)).ToList();
        }
    }
}
