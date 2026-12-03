using System.Globalization;
using SmartX.Api.Models;
using SmartX.Api.DTOs;

namespace SmartX.Api.Services;

/// <summary>
/// Seeds the demo ecosystem: 7 power meters (Part 1), 3 soil-moisture probes, 4 actuators (2 pumps, a valve, a relay),
/// a synthetic activity history so the predictive engine has patterns to suggest from the very first request,
/// a large per-sensor telemetry history so the Part 3 AVL range query has something worth being fast over, and
/// the Part 3 mesh topology (gateway + the same 14 devices, wired as a redundant mesh instead of a star).
/// </summary>
public class DataSeeder
{
    // Fixed MACs so the synthetic history can refer to specific devices.
    public const string MoistureField1 = "A6:CF:12:6E:9C:01";
    public const string MoistureField2 = "A6:CF:12:6E:9C:02";
    public const string MoistureGreenhouse = "A6:CF:12:6E:9C:03";
    public const string PumpA = "A6:CF:12:6E:9D:01";
    public const string PumpB = "A6:CF:12:6E:9D:02";
    public const string Valve1 = "A6:CF:12:6E:9D:03";
    public const string Relay1 = "A6:CF:12:6E:9D:04";
    public const string PowerSubZoneC = "A6:CF:12:6E:9B:03";
    public const string GatewayMac = "A6:CF:12:6E:00:00";

    private readonly ISensorService _sensorService;
    private readonly ITelemetryService _telemetryService;
    private readonly IActivityLog _activityLog;
    private readonly ITelemetryStore _telemetryStore;
    private readonly ITimelineStore _timelineStore;
    private readonly ITelemetryTreeStore _treeStore;
    private readonly IMeshGraphStore _meshStore;

    /// <summary>One entry per sensor created below, kept only so <see cref="SeedTelemetryHistoryAsync"/> can generate a large history for each without re-deriving its metric/value shape.</summary>
    private sealed record SeededSensor(Guid SensorId, string Mac, string MetricName, TelemetryValueType ValueType, double Base, double Variance);
    private readonly List<SeededSensor> _seededSensors = new();

    public DataSeeder(
        ISensorService sensorService,
        ITelemetryService telemetryService,
        IActivityLog activityLog,
        ITelemetryStore telemetryStore,
        ITimelineStore timelineStore,
        ITelemetryTreeStore treeStore,
        IMeshGraphStore meshStore)
    {
        _sensorService = sensorService;
        _telemetryService = telemetryService;
        _activityLog = activityLog;
        _telemetryStore = telemetryStore;
        _timelineStore = timelineStore;
        _treeStore = treeStore;
        _meshStore = meshStore;
    }

    public async Task SeedAsync()
    {
        await SeedPowerSensorsAsync();
        await SeedEnvironmentalSensorsAsync();
        await SeedActuatorsAsync();
        SeedActivityHistory();
        await SeedTelemetryHistoryAsync();
        SeedMesh();
    }

    private async Task SeedPowerSensorsAsync()
    {
        var sensors = new[]
        {
            new { MacAddress = "A6:CF:12:6E:9B:01", Location = "Sub-Zone A", BaseWattage = 100 },
            new { MacAddress = "A6:CF:12:6E:9B:02", Location = "Sub-Zone B", BaseWattage = 150 },
            new { MacAddress = PowerSubZoneC,       Location = "Sub-Zone C", BaseWattage = 200 },
            new { MacAddress = "A6:CF:12:6E:9B:04", Location = "Sub-Zone D", BaseWattage = 250 },
            new { MacAddress = "A6:CF:12:6E:9B:05", Location = "Sub-Zone E", BaseWattage = 300 },
            new { MacAddress = "A6:CF:12:6E:9B:06", Location = "Sub-Zone F", BaseWattage = 350 },
            new { MacAddress = "A6:CF:12:6E:9B:07", Location = "Sub-Zone G", BaseWattage = 400 }
        };

        foreach (var sensor in sensors)
        {
            var registeredSensor = await _sensorService.CreateAsync(
                NewSensor(sensor.MacAddress, SensorCategory.PowerConsumption, sensor.Location, "Zone 1"));

            // Generate wattage readings for this sensor.
            var readings = new string[10][];

            for (int i = 0; i < 10; i++)
            {
                var readingsInThisSlice = Random.Shared.Next(1, 4); // 1 to 3 readings this slice
                var slice = new string[readingsInThisSlice];

                for (int j = 0; j < readingsInThisSlice; j++)
                {
                    var variation = Random.Shared.Next(-10, 11);
                    slice[j] = (sensor.BaseWattage + variation).ToString(CultureInfo.InvariantCulture);
                }

                readings[i] = slice;
            }

            await _telemetryService.IngestBatchAsync(
                registeredSensor.Id,
                new TelemetryBatch<string> { SensorId = registeredSensor.Id, Readings = readings },
                TelemetryValueType.Int,
                MetricNames.PowerWattage);

            _seededSensors.Add(new SeededSensor(registeredSensor.Id, sensor.MacAddress, MetricNames.PowerWattage,
                TelemetryValueType.Int, sensor.BaseWattage, 10));
        }
    }

    private async Task SeedEnvironmentalSensorsAsync()
    {
        var probes = new[]
        {
            (Mac: MoistureField1, Location: "Field 1", Base: 55.0),
            (Mac: MoistureField2, Location: "Field 2", Base: 48.0),
            (Mac: MoistureGreenhouse, Location: "Greenhouse", Base: 62.0)
        };

        foreach (var probe in probes)
        {
            var sensor = await _sensorService.CreateAsync(
                NewSensor(probe.Mac, SensorCategory.Environmental, probe.Location, "Zone 2"));

            var slice = Enumerable.Range(0, 5)
                .Select(_ => (probe.Base + Random.Shared.NextDouble() * 6 - 3).ToString("0.0", CultureInfo.InvariantCulture))
                .ToArray();

            await _telemetryService.IngestBatchAsync(
                sensor.Id,
                new TelemetryBatch<string> { SensorId = sensor.Id, Readings = new[] { slice } },
                TelemetryValueType.Float,
                MetricNames.SoilMoisture);

            _seededSensors.Add(new SeededSensor(sensor.Id, probe.Mac, MetricNames.SoilMoisture,
                TelemetryValueType.Float, probe.Base, 3));
        }
    }

    private async Task SeedActuatorsAsync()
    {
        var actuators = new[]
        {
            (Mac: PumpA, Name: "Pump A", Parent: "Field 1", Metric: MetricNames.PumpState),
            (Mac: PumpB, Name: "Pump B", Parent: "Field 2", Metric: MetricNames.PumpState),
            (Mac: Valve1, Name: "Valve 1", Parent: "Greenhouse", Metric: MetricNames.ValveState),
            (Mac: Relay1, Name: "Relay 1", Parent: "Zone 1", Metric: MetricNames.RelayState)
        };

        foreach (var a in actuators)
        {
            var sensor = await _sensorService.CreateAsync(NewSensor(a.Mac, SensorCategory.Actuator, a.Name, a.Parent));

            await _telemetryService.IngestBatchAsync(
                sensor.Id,
                new TelemetryBatch<string> { SensorId = sensor.Id, Readings = new[] { new[] { "false" } } },
                TelemetryValueType.Bool,
                a.Metric);

            // Actuators are not part of the bulk history (boolean on/off has nothing meaningful to range-query);
            // they still get seeded as mesh nodes below.
        }
    }

    /// <summary>
    /// Synthetic past behaviour for the predictive engine (events are placed hours ago, well apart from each other):
    ///  - Low moisture in Field 1 -> user searches "pump a" -> turns Pump A on (6 of 7 times)
    ///  - Power spike in Sub-Zone C -> user turns Relay 1 off (4 of 5 times)
    ///  - Greenhouse probe disconnects -> user searches "greenhouse" (3 of 3 times)
    /// </summary>
    private void SeedActivityHistory()
    {
        var t = DateTime.UtcNow.AddHours(-12);

        for (var i = 0; i < 7; i++)
        {
            t = t.AddMinutes(20);
            AddAlert(t, AlertType.LowMoisture, MoistureField1, "Low moisture on Field 1");
            if (i == 6) continue; // one occurrence the user did not react to
            AddSearch(t.AddSeconds(8), "pump a");
            AddCommand(t.AddSeconds(15), CommandType.TurnOn, PumpA, "Turn on Pump A");
        }

        for (var i = 0; i < 5; i++)
        {
            t = t.AddMinutes(20);
            AddAlert(t, AlertType.PowerSpike, PowerSubZoneC, "PowerSpike on Sub-Zone C");
            if (i == 4) continue;
            AddCommand(t.AddSeconds(12), CommandType.TurnOff, Relay1, "Turn off Relay 1");
        }

        for (var i = 0; i < 3; i++)
        {
            t = t.AddMinutes(20);
            AddAlert(t, AlertType.Disconnected, MoistureGreenhouse, "Disconnected: Greenhouse");
            AddSearch(t.AddSeconds(10), "greenhouse");
        }
    }

    /// <summary>
    /// Part 3: several thousand readings per power/environmental sensor, spread across the last 6 hours, inserted
    /// directly into the store/timeline/tree (bypassing the processor/queue) so startup stays fast and this burst
    /// does not spam SignalR or raise spurious alerts. This is what makes the AVL-vs-linear-scan benchmark
    /// (api/telemetry/{id}/benchmark) show a real difference instead of comparing two near-instant scans.
    /// </summary>
    private Task SeedTelemetryHistoryAsync()
    {
        const int readingsPerSensor = 3000;
        var windowStart = DateTime.UtcNow.AddHours(-6);

        foreach (var s in _seededSensors)
        {
            for (var i = 0; i < readingsPerSensor; i++)
            {
                var timestamp = windowStart.AddSeconds(Random.Shared.NextDouble() * TimeSpan.FromHours(6).TotalSeconds);
                var value = s.Base + (Random.Shared.NextDouble() * 2 - 1) * s.Variance;

                var rawValue = s.ValueType == TelemetryValueType.Int
                    ? ((int)Math.Round(value)).ToString(CultureInfo.InvariantCulture)
                    : value.ToString("0.00", CultureInfo.InvariantCulture);

                var reading = new SensorReading
                {
                    SensorId = s.SensorId,
                    Timestamp = timestamp,
                    MetricName = s.MetricName,
                    ValueType = s.ValueType,
                    Value = rawValue
                };

                _telemetryStore.AddAsync(reading).GetAwaiter().GetResult();
                _timelineStore.Add(reading);
                _treeStore.Insert(reading);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Part 3: the mesh network. One gateway plus the 14 already-registered sensors/actuators above (reusing
    /// their real MACs, per the brief), wired with deliberate redundancy -- every non-gateway node has at least
    /// two neighbours, so there is always more than one way to reach the gateway and the self-healing demo has
    /// something to re-route around.
    /// </summary>
    private void SeedMesh()
    {
        var nodes = new List<MeshNode>
        {
            new() { Mac = GatewayMac, Name = "Gateway", Role = MeshNodeRole.Gateway, X = 400, Y = 300 },
            new() { Mac = "A6:CF:12:6E:9B:01", Name = "Sub-Zone A", Role = MeshNodeRole.Sensor, X = 150, Y = 100 },
            new() { Mac = "A6:CF:12:6E:9B:02", Name = "Sub-Zone B", Role = MeshNodeRole.Sensor, X = 300, Y = 80 },
            new() { Mac = PowerSubZoneC,       Name = "Sub-Zone C", Role = MeshNodeRole.Sensor, X = 450, Y = 70 },
            new() { Mac = "A6:CF:12:6E:9B:04", Name = "Sub-Zone D", Role = MeshNodeRole.Sensor, X = 600, Y = 100 },
            new() { Mac = "A6:CF:12:6E:9B:05", Name = "Sub-Zone E", Role = MeshNodeRole.Sensor, X = 680, Y = 250 },
            new() { Mac = "A6:CF:12:6E:9B:06", Name = "Sub-Zone F", Role = MeshNodeRole.Sensor, X = 650, Y = 420 },
            new() { Mac = "A6:CF:12:6E:9B:07", Name = "Sub-Zone G", Role = MeshNodeRole.Sensor, X = 500, Y = 500 },
            new() { Mac = MoistureField1,      Name = "Field 1 Probe", Role = MeshNodeRole.Sensor, X = 300, Y = 520 },
            new() { Mac = MoistureField2,      Name = "Field 2 Probe", Role = MeshNodeRole.Sensor, X = 150, Y = 450 },
            new() { Mac = MoistureGreenhouse,  Name = "Greenhouse Probe", Role = MeshNodeRole.Sensor, X = 100, Y = 300 },
            new() { Mac = PumpA,   Name = "Pump A",  Role = MeshNodeRole.Sensor, X = 230, Y = 490 },
            new() { Mac = PumpB,   Name = "Pump B",  Role = MeshNodeRole.Sensor, X = 120, Y = 380 },
            new() { Mac = Valve1,  Name = "Valve 1",  Role = MeshNodeRole.Sensor, X = 180, Y = 230 },
            new() { Mac = Relay1,  Name = "Relay 1",  Role = MeshNodeRole.Sensor, X = 320, Y = 180 }
        };

        var positions = nodes.ToDictionary(n => n.Mac, n => (n.X, n.Y), StringComparer.OrdinalIgnoreCase);

        // Deliberately not a star and not a tree: every link below plus its mirror gives several nodes more than
        // one route to the gateway, which is the whole point of a mesh (and of the self-healing demo).
        var links = new (string A, string B)[]
        {
            (GatewayMac, "A6:CF:12:6E:9B:02"), (GatewayMac, PowerSubZoneC), (GatewayMac, "A6:CF:12:6E:9B:05"),
            (GatewayMac, Relay1),
            ("A6:CF:12:6E:9B:01", "A6:CF:12:6E:9B:02"), ("A6:CF:12:6E:9B:01", Relay1), ("A6:CF:12:6E:9B:01", Valve1),
            ("A6:CF:12:6E:9B:02", PowerSubZoneC), ("A6:CF:12:6E:9B:02", Relay1),
            (PowerSubZoneC, "A6:CF:12:6E:9B:04"),
            ("A6:CF:12:6E:9B:04", "A6:CF:12:6E:9B:05"),
            ("A6:CF:12:6E:9B:05", "A6:CF:12:6E:9B:06"),
            ("A6:CF:12:6E:9B:06", "A6:CF:12:6E:9B:07"), ("A6:CF:12:6E:9B:06", "A6:CF:12:6E:9B:05"),
            ("A6:CF:12:6E:9B:07", MoistureField1), ("A6:CF:12:6E:9B:07", PumpA),
            (MoistureField1, PumpA), (MoistureField1, MoistureField2),
            (MoistureField2, PumpB), (MoistureField2, PumpA),
            (PumpB, MoistureGreenhouse),
            (MoistureGreenhouse, Valve1), (MoistureGreenhouse, PumpB),
            (Valve1, Relay1)
        };

        var edges = links.Select(l =>
        {
            var (ax, ay) = positions[l.A];
            var (bx, by) = positions[l.B];
            var distance = Math.Sqrt(Math.Pow(ax - bx, 2) + Math.Pow(ay - by, 2));
            var weight = Math.Round(distance / 10.0, 2);          // power cost: see MeshEdge.Weight doc comment
            var signal = Math.Round(Math.Max(0, 100 - weight * 2), 1);

            return new MeshEdge { NodeA = l.A, NodeB = l.B, Weight = weight, SignalStrength = signal };
        }).ToList();

        _meshStore.Seed(nodes, edges, GatewayMac);
    }

    private void AddAlert(DateTime at, AlertType type, string mac, string description) =>
        _activityLog.Record(new ActivityEvent { Timestamp = at, Type = ActivityType.Alert, MacAddress = mac, Key = ActivityKeys.Alert(type, mac), Description = description });

    private void AddSearch(DateTime at, string text) =>
        _activityLog.Record(new ActivityEvent { Timestamp = at, Type = ActivityType.Search, Key = ActivityKeys.Search(text), Description = $"Searched devices: {text}" });

    private void AddCommand(DateTime at, CommandType type, string mac, string description) =>
        _activityLog.Record(new ActivityEvent { Timestamp = at, Type = ActivityType.Command, MacAddress = mac, Key = ActivityKeys.Command(type, mac), Description = description });

    private static CreateSensorDto NewSensor(string mac, SensorCategory category, string location, string zone) => new()
    {
        MacAddress = mac,
        Category = category,
        Location = new DeploymentLocationDto
        {
            Name = location,
            ParentLocation = new DeploymentLocationDto
            {
                Name = zone,
                ParentLocation = new DeploymentLocationDto { Name = "Facility A" }
            }
        },
        Attachments = new List<IFormFile>()
    };
}
