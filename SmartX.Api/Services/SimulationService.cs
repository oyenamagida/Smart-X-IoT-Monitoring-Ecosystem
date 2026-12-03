using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class SimulationService : ISimulationService
{
    private readonly ITelemetryService _telemetry;
    private readonly IDeviceRegistry _registry;
    private readonly SmartXOptions _options;

    public SimulationService(ITelemetryService telemetry, IDeviceRegistry registry, IOptions<SmartXOptions> options)
    {
        _telemetry = telemetry;
        _registry = registry;
        _options = options.Value;
    }

    public Task<IngestResultDto> TriggerCriticalAlertAsync(CriticalAlertRequestDto request)
    {
        var (category, metric, valueType, value) = request.Kind switch
        {
            AlertType.PowerSpike => (SensorCategory.PowerConsumption, MetricNames.PowerWattage, TelemetryValueType.Int,
                ((int)_options.PowerSpikeWatts + 150).ToString()),
            AlertType.LowMoisture => (SensorCategory.Environmental, MetricNames.SoilMoisture, TelemetryValueType.Float,
                Math.Max(1, _options.LowMoisturePercent - 8).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)),
            AlertType.OutOfRange => (SensorCategory.PowerConsumption, MetricNames.PowerWattage, TelemetryValueType.Int, "-50"),
            _ => throw new ArgumentException("Kind must be PowerSpike, LowMoisture or OutOfRange (disconnects happen when a device goes silent).")
        };

        var mac = request.MacAddress;
        if (string.IsNullOrWhiteSpace(mac))
        {
            mac = _registry.GetAll().Where(d => d.Category == category).OrderBy(d => d.MacAddress).FirstOrDefault()?.MacAddress;
            if (mac == null)
                throw new ArgumentException($"No {category} device is registered.");
        }

        return _telemetry.IngestAsync(new TelemetryReadingDto
        {
            MacAddress = mac, MetricName = metric, ValueType = valueType, Value = value
        });
    }

    public async Task<int> FloodStandardQueueAsync(int count)
    {
        count = Math.Clamp(count, 1, 1000);

        var device = _registry.GetAll().Where(d => d.Category == SensorCategory.PowerConsumption)
            .OrderBy(d => d.MacAddress).FirstOrDefault()
            ?? throw new ArgumentException("No power sensor is registered.");

        for (var i = 0; i < count; i++)
        {
            await _telemetry.IngestAsync(new TelemetryReadingDto
            {
                MacAddress = device.MacAddress,
                MetricName = MetricNames.PowerWattage,
                ValueType = TelemetryValueType.Int,
                Value = Random.Shared.Next(90, 120).ToString()
            });
        }

        return count;
    }
}
