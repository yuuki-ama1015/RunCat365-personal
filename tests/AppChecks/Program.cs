using System.Runtime.ExceptionServices;

namespace AppChecks
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            ExceptionDispatchInfo? failure = null;
            var worker = new Thread(() =>
            {
                try
                {
                    RunAll();
                }
                catch (Exception exception)
                {
                    failure = ExceptionDispatchInfo.Capture(exception);
                }
            });
            worker.SetApartmentState(ApartmentState.STA);
            worker.Start();
            worker.Join();

            if (failure is not null)
            {
                Console.Error.WriteLine($"FAIL: {failure.SourceException}");
                return 1;
            }

            if (args.Contains("--probe"))
            {
                return TemperatureProbe.Run() ? 0 : 1;
            }
            return 0;
        }

        private static void RunAll()
        {
            TemperatureFilteringChecks.Run();
            TemperatureSelectionChecks.Run();
            TemperatureRangeChecks.Run();
            StartupCommandChecks.Run();
            AssetNameChecks.Run();
            LoadMappingChecks.Run();
            ProfileChecks.Run();
            GifSamplingChecks.Run();
            TrayIndicatorChecks.Run();
            StillSetEditorChecks.Run();
            LocalizationChecks.Run();
            LayoutChecks.Run();
        }
    }
}
