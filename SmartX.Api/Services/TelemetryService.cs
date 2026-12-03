using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class TelemetryService : ITelemetryService
{
    private readonly ITelemetryStore _store;
    private readonly IDeviceRegistry _registry;
    private readonly ITimelineStore _timeline;
    private readonly ITelemetryTreeStore _tree;
    private readonly ITelemetryQueue _queue;
    private readonly ITelemetryProcessor _processor;
    private readonly SmartXOptions _options;

    public TelemetryService(ITelemetryStore store, IDeviceRegistry registry, ITimelineStore timeline,
        ITelemetryTreeStore tree, ITelemetryQueue queue, ITelemetryProcessor processor, IOptions<SmartXOptions> options)
    {
        _store = store;
        _registry = registry;
        _timeline = timeline;
        _tree = tree;
        _queue = queue;
        _processor = processor;
        _options = options.Value;
    }

    public Task<IngestResultDto> IngestAsync(TelemetryReadingDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.MetricName))
            throw new ArgumentException("Metric name is required.");

        // O(1) device lookup in the live dictionary (was a linear scan of the sensor list).
        if (!_registry.TryGet(dto.MacAddress ?? string.Empty, out var device))
            throw new ArgumentException($"No sensor registered with MAC address {dto.MacAddress}.");

        // Reject malformed values now so the caller gets a 400, not a silent failure in the worker.
        TelemetryParser.Validate(dto.ValueType, dto.Value);

        var critical = AlertRules.Evaluate(_options, device.Category, dto.MetricName, dto.ValueType, dto.Value);

        var packet = new QueuedPacket
        {
            SensorId = device.SensorId,
            MacAddress = device.MacAddress,
            MetricName = dto.MetricName.Trim(),
            ValueType = dto.ValueType,
            RawValue = dto.Value,
            ReceivedAt = DateTime.UtcNow,
            IsCritical = critical != null,
            CriticalReason = critical
        };

        _queue.Enqueue(packet);

        return Task.FromResult(new IngestResultDto
        {
            Accepted = true,
            PacketId = packet.PacketId,
            MacAddress = packet.MacAddress,
            IsCritical = packet.IsCritical,
            CriticalReason = packet.CriticalReason,
            Queue = packet.IsCritical ? "Priority" : "Standard",
            ReceivedAt = packet.ReceivedAt
        });
    }

    public async Task<List<SensorReading>> IngestBatchAsync(Guid sensorId, TelemetryBatch<string> batch, TelemetryValueType valueType, string metricName)
    {
        if (!_registry.TryGetBySensorId(sensorId, out var device))
            throw new ArgumentException($"No sensor registered with id {sensorId}.");

        var storedReadings = new List<SensorReading>();

        foreach (var timeSlice in batch.Readings)
        {
            foreach (var rawValue in timeSlice)
            {
                TelemetryParser.Validate(valueType, rawValue);

                var reading = await _processor.ProcessAsync(new QueuedPacket
                {
                    SensorId = sensorId,
                    MacAddress = device.MacAddress,
                    MetricName = metricName,
                    ValueType = valueType,
                    RawValue = rawValue,
                    ReceivedAt = DateTime.UtcNow
                });

                if (reading != null)
                    storedReadings.Add(reading);
            }
        }

        return storedReadings;
    }

    public Task<IReadOnlyList<SensorReading>?> GetTimelineAsync(Guid sensorId, DateTime? from, DateTime? to, string? metric)
    {
        if (!_registry.TryGetBySensorId(sensorId, out _))
            return Task.FromResult<IReadOnlyList<SensorReading>?>(null);

        return Task.FromResult<IReadOnlyList<SensorReading>?>(_timeline.Get(sensorId, NormalizeUtc(from), NormalizeUtc(to), metric));
    }

    // Query-string dates may arrive as Local or Unspecified; every stored timestamp is UTC.
    private static DateTime? NormalizeUtc(DateTime? value) => value == null ? null
        : value.Value.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            : value.Value.ToUniversalTime();

    public QueueStatusDto GetQueueStatus()
    {
        var s = _queue.GetStatus();
        return new QueueStatusDto
        {
            StandardDepth = s.StandardDepth, PriorityDepth = s.PriorityDepth, TotalEnqueued = s.TotalEnqueued,
            TotalProcessed = s.TotalProcessed, PriorityProcessed = s.PriorityProcessed, Paused = s.Paused
        };
    }

    public void SetQueuePaused(bool paused) => _queue.SetPaused(paused);

    public async Task<PowerComparisonResult> GetLoadComparisonAsync(Guid sensor1, Guid sensor2)
{
    var sensor1Data = await _store.GetBySensorIdAsync(sensor1);
    var sensor2Data = await _store.GetBySensorIdAsync(sensor2);

    if (sensor1Data.Count == 0)
        throw new ArgumentException("This sensor has no data");

    if (sensor2Data.Count == 0)
        throw new ArgumentException("This sensor has no data");

    var latestRecord1 = sensor1Data.OrderByDescending(x => x.Timestamp).FirstOrDefault();
    var latestRecord2 = sensor2Data.OrderByDescending(x => x.Timestamp).FirstOrDefault();

    if (latestRecord1!.MetricName.ToLower() != "power_wattage" || latestRecord2!.MetricName.ToLower() != "power_wattage")
        throw new ArgumentException("Uncomparable data types");

    var watts1 = double.Parse(latestRecord1.Value);
    var watts2 = double.Parse(latestRecord2.Value);

    var reading1 = new PowerReading(watts1);
    var reading2 = new PowerReading(watts2);

    var higher = reading1 > reading2;
    var lower = reading1 < reading2;

    return new PowerComparisonResult
    {
        Sensor1Reading = reading1,
        Sensor2Reading = reading2,
        AggregateLoad = reading1 + reading2,
        Difference = higher ? reading1 - reading2 : reading2 - reading1,
        Sensor1HasHigherLoad = higher
    };
}

    public async Task<IReadOnlyList<SensorReading>> GetHistoryAsync(Guid sensorId)
    {
        return await _store.GetBySensorIdAsync(sensorId);
    }

    public Task<TelemetryRangeResultDto?> GetRangeAsync(Guid sensorId, DateTime from, DateTime to, string? metric)
    {
        if (!_registry.TryGetBySensorId(sensorId, out _))
            return Task.FromResult<TelemetryRangeResultDto?>(null);

        return Task.FromResult<TelemetryRangeResultDto?>(
            _tree.RangeQuery(sensorId, NormalizeUtc(from)!.Value, NormalizeUtc(to)!.Value, metric));
    }

    public Task<TelemetryLogPageDto?> GetLogAsync(Guid sensorId, DateTime? from, DateTime? to, string? metric, int page, int pageSize)
    {
        if (!_registry.TryGetBySensorId(sensorId, out _))
            return Task.FromResult<TelemetryLogPageDto?>(null);

        return Task.FromResult<TelemetryLogPageDto?>(
            _tree.GetLogPage(sensorId, NormalizeUtc(from), NormalizeUtc(to), metric, page, pageSize));
    }

    public Task<TelemetryBenchmarkResultDto?> GetBenchmarkAsync(Guid sensorId, DateTime from, DateTime to, string? metric)
    {
        if (!_registry.TryGetBySensorId(sensorId, out _))
            return Task.FromResult<TelemetryBenchmarkResultDto?>(null);

        return Task.FromResult<TelemetryBenchmarkResultDto?>(
            _tree.Benchmark(sensorId, NormalizeUtc(from)!.Value, NormalizeUtc(to)!.Value, metric));
    }
}
