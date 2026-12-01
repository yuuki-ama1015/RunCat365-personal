using System.Reflection;
using LibreHardwareMonitor.Hardware;
using RunCat365;

namespace AppChecks
{
    internal static class TemperatureFilteringChecks
    {
        internal static void Run()
        {
            var read = typeof(TemperatureRepository).GetMethod(
                "TryReadCelsius",
                BindingFlags.NonPublic | BindingFlags.Static
            )!;

            var cases = new (string Name, float? Value, SensorType SensorType, bool Expected)[]
            {
                ("CPU Package", 65, SensorType.Temperature, true),
                ("CPU Core #1", 55, SensorType.Temperature, true),
                ("CPU Core #1 Distance to TjMax", 45, SensorType.Temperature, false),
                ("CPU Package", null, SensorType.Temperature, false),
                ("CPU Package", float.NaN, SensorType.Temperature, false),
                ("CPU Package", float.PositiveInfinity, SensorType.Temperature, false),
                ("CPU Package", float.NegativeInfinity, SensorType.Temperature, false),
                ("CPU Package", -51, SensorType.Temperature, false),
                ("CPU Package", 151, SensorType.Temperature, false),
                ("CPU Package", 60, SensorType.Load, false),
            };
            foreach (var (name, value, sensorType, expected) in cases)
            {
                var sensor = DispatchProxy.Create<ISensor, SensorProxy>();
                var proxy = (SensorProxy)sensor;
                proxy.Name = name;
                proxy.Value = value;
                proxy.SensorType = sensorType;
                object?[] arguments = [sensor, 0f];
                var accepted = (bool)read.Invoke(null, arguments)!;
                Check.Equal(expected, accepted, $"accepted {name}={value} ({sensorType})");
                if (accepted) Check.Equal(value, (float?)(float)arguments[1]!, $"reading {name}");
            }
            Check.Pass("temperature filtering", cases.Length);
        }
    }

    public class SensorProxy : DispatchProxy
    {
        public string Name { get; set; } = "";
        public float? Value { get; set; }
        public SensorType SensorType { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
        {
            "get_Name" => Name,
            "get_Value" => Value,
            "get_SensorType" => SensorType,
            _ => throw new NotSupportedException(targetMethod?.Name),
        };
    }
}
