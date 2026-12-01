using RunCat365;

namespace AppChecks
{
    internal static class TemperatureProbe
    {
        private const int SampleCount = 5;

        internal static bool Run()
        {
            Console.WriteLine($"PawnIO ready: {TemperatureRepository.IsPawnIoReady}");
            var repository = new TemperatureRepository();
            var validSamples = 0;
            try
            {
                for (var index = 0; index < SampleCount; index++)
                {
                    repository.Update();
                    var sample = repository.Get();
                    if (sample is not TemperatureInfo info)
                    {
                        Console.WriteLine($"Sample {index + 1}: unavailable");
                    }
                    else
                    {
                        Check.That(
                            float.IsFinite(info.MaximumCelsius) && float.IsFinite(info.AverageCelsius),
                            "Non-finite live temperature."
                        );
                        Console.WriteLine($"Sample {index + 1}: source={info.Source}, max={info.MaximumCelsius:F1}C, average={info.AverageCelsius:F1}C");
                        validSamples++;
                    }
                    Thread.Sleep(1000);
                }
            }
            finally
            {
                repository.Close();
            }
            return validSamples == SampleCount;
        }
    }
}
