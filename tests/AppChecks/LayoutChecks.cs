using System.Globalization;
using RunCat365;
using RunCat365.Properties;

namespace AppChecks
{
    internal static class LayoutChecks
    {
        private static readonly string[] Cultures = ["en", "de", "es", "fr", "ja", "ko", "zh-CN", "zh-TW"];

        internal static void Run()
        {
            var originalCulture = Thread.CurrentThread.CurrentUICulture;
            var problems = new List<string>();
            try
            {
                var repository = new StillSetRepository();
                foreach (var cultureName in Cultures)
                {
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                    using var form = new StillSetForm(repository);
                    CollectButtonOverflow(form, cultureName, problems);
                    CollectHintOverflow(form, cultureName, problems);
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = originalCulture;
            }
            Check.That(problems.Count == 0, "still set editor text does not fit:\n  " + string.Join("\n  ", problems));
            Check.Pass("still set editor layout", Cultures.Length);
        }

        private static void CollectButtonOverflow(Form form, string cultureName, List<string> problems)
        {
            foreach (var button in form.Controls.OfType<Button>())
            {
                var needed = button.GetPreferredSize(Size.Empty).Width;
                if (button.Width < needed)
                {
                    problems.Add($"{cultureName}: button '{button.Text}' needs {needed}px, has {button.Width}px");
                }
            }
        }

        private static void CollectHintOverflow(Form form, string cultureName, List<string> problems)
        {
            var hintLabel = form.Controls.OfType<Label>().Single(label => !label.AutoSize);
            var longestHints = new[]
            {
                string.Format(Strings.StillSet_HintNeedFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, 0),
                string.Format(Strings.StillSet_HintOkFormat, StillSetRepository.MIN_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT, StillSetRepository.MAX_FRAME_COUNT),
            };
            foreach (var hint in longestHints)
            {
                var needed = TextRenderer.MeasureText(
                    hint,
                    hintLabel.Font,
                    new Size(hintLabel.Width, int.MaxValue),
                    TextFormatFlags.WordBreak
                );
                if (hintLabel.Height < needed.Height)
                {
                    problems.Add($"{cultureName}: hint needs {needed.Height}px height, has {hintLabel.Height}px: {hint}");
                }
            }
        }
    }
}
