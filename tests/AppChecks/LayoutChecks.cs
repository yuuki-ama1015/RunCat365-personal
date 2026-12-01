using System.Globalization;
using System.Reflection;
using RunCat365;

namespace AppChecks
{
    internal static class LayoutChecks
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const int ButtonBorderAllowance = 4;
        private static readonly string[] Cultures = ["en", "de", "es", "fr", "ja", "ko", "zh-CN", "zh-TW"];
        private static readonly float[] DisplayScales = [1.0f, 1.25f, 1.5f, 2.0f];
        private static int skippedForScreenSize;

        internal static void Run()
        {
            var originalCulture = Thread.CurrentThread.CurrentUICulture;
            var problems = new List<string>();
            var stillSetRepository = new StillSetRepository();
            var customRunnerRepository = new CustomRunnerRepository();
            try
            {
                foreach (var cultureName in Cultures)
                {
                    Thread.CurrentThread.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
                    foreach (var scale in DisplayScales)
                    {
                        var context = $"{cultureName} at {scale:P0}";
                        using (var stillSetForm = new StillSetForm(stillSetRepository))
                        {
                            Inspect(stillSetForm, scale, 16, "RebuildFrameGrid", $"still set editor, {context}", problems);
                        }
                        using (var customRunnerForm = new CustomRunnerForm(customRunnerRepository, _ => { }, _ => { }))
                        {
                            Inspect(customRunnerForm, scale, 12, "OnFramesChanged", $"custom runner editor, {context}", problems);
                        }
                    }
                }
            }
            finally
            {
                Thread.CurrentThread.CurrentUICulture = originalCulture;
            }
            Check.That(
                problems.Count == 0,
                $"{problems.Count} layout problems:\n  " + string.Join("\n  ", problems.Distinct().Take(200))
            );
            Check.Pass("editor layout", Cultures.Length * DisplayScales.Length * 2);
            if (skippedForScreenSize > 0)
            {
                Console.WriteLine($"  {skippedForScreenSize} window edge checks skipped: the content is wider or taller than this machine's screen.");
            }
        }

        private static void Inspect(
            Form form,
            float scale,
            int frameCount,
            string rebuildMethodName,
            string context,
            List<string> problems
        )
        {
            ScaleFonts(form, scale);
            var frames = (List<Bitmap>)form.GetType().GetField("pendingFrames", PrivateInstance)!.GetValue(form)!;
            for (var index = 0; index < frameCount; index++) frames.Add(new Bitmap(32, 32));
            form.GetType().GetField("selectedFrameIndex", PrivateInstance)!.SetValue(form, 0);
            form.GetType().GetMethod(rebuildMethodName, PrivateInstance)!.Invoke(form, null);
            _ = form.Handle;
            form.PerformLayout();
            CollectProblems(form, context, problems);
        }

        private static void ScaleFonts(Control root, float scale)
        {
            if (scale == 1.0f) return;
            var originalFonts = AllControls(root).Prepend(root).Select(control => (control, control.Font)).ToList();
            foreach (var (control, font) in originalFonts)
            {
                control.Font = new Font(font.FontFamily, font.SizeInPoints * scale, font.Style, GraphicsUnit.Point);
            }
        }

        private static void CollectProblems(Form form, string context, List<string> problems)
        {
            foreach (var control in AllControls(form))
            {
                var name = Describe(control);

                if (control is Button button && !string.IsNullOrEmpty(button.Text))
                {
                    var text = TextRenderer.MeasureText(button.Text, button.Font, Size.Empty, TextFormatFlags.NoPadding);
                    var needed = new Size(text.Width + ButtonBorderAllowance, text.Height + ButtonBorderAllowance);
                    if (button.Width < needed.Width || button.Height < needed.Height)
                    {
                        problems.Add($"{context}: {name} needs {needed.Width}x{needed.Height}, has {button.Width}x{button.Height}");
                    }
                }
                else if (control is Label { AutoSize: false } label && !string.IsNullOrEmpty(label.Text))
                {
                    var needed = TextRenderer.MeasureText(
                        label.Text,
                        label.Font,
                        new Size(label.ClientSize.Width, int.MaxValue),
                        TextFormatFlags.WordBreak | TextFormatFlags.NoPadding
                    );
                    if (label.ClientSize.Width < needed.Width || label.ClientSize.Height < needed.Height)
                    {
                        problems.Add($"{context}: {name} needs {needed.Width}x{needed.Height}, has {label.ClientSize.Width}x{label.ClientSize.Height}");
                    }
                }
                else if (control is TextBox textBox && textBox.Height < textBox.PreferredHeight)
                {
                    problems.Add($"{context}: {name} needs height {textBox.PreferredHeight}, has {textBox.Height}");
                }

                var parent = control.Parent;
                if (parent is null || parent is ScrollableControl { AutoScroll: true }) continue;
                if (control.Right > parent.ClientSize.Width || control.Bottom > parent.ClientSize.Height)
                {
                    if (parent is Form && ExceedsScreen(form, control))
                    {
                        skippedForScreenSize++;
                        continue;
                    }
                    problems.Add($"{context}: {name} at {control.Bounds} is cut off by {Describe(parent)} ({parent.ClientSize.Width}x{parent.ClientSize.Height})");
                }
            }
        }

        private static bool ExceedsScreen(Form form, Control content)
        {
            var screen = Screen.FromControl(form).WorkingArea.Size;
            var frame = form.Size - form.ClientSize;
            var neededWidth = content.Right + form.Padding.Right + frame.Width;
            var neededHeight = content.Bottom + form.Padding.Bottom + frame.Height;
            return neededWidth > screen.Width || neededHeight > screen.Height;
        }

        private static IEnumerable<Control> AllControls(Control root)
        {
            foreach (Control child in root.Controls)
            {
                yield return child;
                foreach (var descendant in AllControls(child)) yield return descendant;
            }
        }

        private static string Describe(Control control)
        {
            var text = string.IsNullOrEmpty(control.Text) || control is TextBox or Form
                ? ""
                : $" '{control.Text.Replace("\n", " ")}'";
            return $"{control.GetType().Name}{text}";
        }
    }
}
