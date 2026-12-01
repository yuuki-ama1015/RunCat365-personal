using System.Reflection;
using LibreHardwareMonitor.Hardware;
using RunCat365;

namespace AppChecks
{
    internal static class TemperatureSelectionChecks
    {
        internal static void Run()
        {
            var summarize = typeof(TemperatureRepository).GetMethod(
                "SummarizeHardwareTemperatures",
                BindingFlags.NonPublic | BindingFlags.Static
            )!;
            TemperatureInfo? Summarize(params IHardware[] hardware) =>
                (TemperatureInfo?)summarize.Invoke(null, [hardware]);

            var cases = new (string Name, IHardware[] Hardware, float? ExpectedMaximum, float? ExpectedAverage)[]
            {
                ("package wins over cores",
                    [Cpu(("CPU Package", 70), ("CPU Core #1", 60), ("CPU Core #2", 50))], 70, 55),
                ("cores without package",
                    [Cpu(("CPU Core #1", 60), ("CPU Core #2", 50))], 60, 55),
                ("virtual machine zero readings",
                    [Cpu(("CPU Package", 0), ("CPU Core #1", 0))], null, null),
                ("zero core ignored next to a real package",
                    [Cpu(("CPU Package", 48), ("CPU Core #1", 0))], 48, 48),
                ("unread sensors",
                    [Cpu(("CPU Package", null), ("CPU Core #1", null))], null, null),
                ("distance to TjMax is not a temperature",
                    [Cpu(("CPU Core #1 Distance to TjMax", 40))], null, null),
                ("motherboard CPU sensor fallback",
                    [Board(("CPU", 0), ("CPU Socket", 52), ("System", 35))], 52, 52),
                ("motherboard other sensors fallback",
                    [Board(("Temperature #1", 35), ("Temperature #2", 2), ("Temperature #3", 120))], 35, 35),
                ("nested SuperIO sensors",
                    [Board([], Hardware(HardwareType.SuperIO, [("CPU Core", 44)], []))], 44, 44),
                ("no hardware", [], null, null),
            };
            foreach (var (name, hardware, expectedMaximum, expectedAverage) in cases)
            {
                var info = Summarize(hardware);
                Check.Equal(expectedMaximum, info?.MaximumCelsius, $"{name}: maximum");
                Check.Equal(expectedAverage, info?.AverageCelsius, $"{name}: average");
            }
            Check.Pass("temperature sensor selection", cases.Length);
        }

        private static IHardware Cpu(params (string Name, float? Value)[] sensors)
        {
            return Hardware(HardwareType.Cpu, sensors, []);
        }

        private static IHardware Board(params (string Name, float? Value)[] sensors)
        {
            return Hardware(HardwareType.Motherboard, sensors, []);
        }

        private static IHardware Board((string Name, float? Value)[] sensors, params IHardware[] subHardware)
        {
            return Hardware(HardwareType.Motherboard, sensors, subHardware);
        }

        private static IHardware Hardware(
            HardwareType hardwareType,
            (string Name, float? Value)[] sensors,
            IHardware[] subHardware
        )
        {
            var hardware = DispatchProxy.Create<IHardware, HardwareProxy>();
            var proxy = (HardwareProxy)hardware;
            proxy.HardwareType = hardwareType;
            proxy.SubHardware = subHardware;
            proxy.Sensors = sensors
                .Select(sensor =>
                {
                    var created = DispatchProxy.Create<ISensor, SensorProxy>();
                    var sensorProxy = (SensorProxy)created;
                    sensorProxy.Name = sensor.Name;
                    sensorProxy.Value = sensor.Value;
                    sensorProxy.SensorType = SensorType.Temperature;
                    return created;
                })
                .ToArray();
            return hardware;
        }
    }

    public class HardwareProxy : DispatchProxy
    {
        public HardwareType HardwareType { get; set; }
        public ISensor[] Sensors { get; set; } = [];
        public IHardware[] SubHardware { get; set; } = [];

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => targetMethod?.Name switch
        {
            "get_HardwareType" => HardwareType,
            "get_Sensors" => Sensors,
            "get_SubHardware" => SubHardware,
            "get_Name" => HardwareType.ToString(),
            "Update" => null,
            _ => throw new NotSupportedException(targetMethod?.Name),
        };
    }
}
