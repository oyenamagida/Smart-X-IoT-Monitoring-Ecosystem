using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class TimelineStore : ITimelineStore
{
    // WHY SortedDictionary<DateTime, SensorReading>: the frontend renders timelines, so history must come out in
    // timestamp order. A SortedDictionary keeps keys sorted on insert (O(log n)) and enumerates in order, so no
    // re-sorting per request. One dictionary per sensor keeps each timeline independent.
    private readonly Dictionary<Guid, SortedDictionary<DateTime, SensorReading>> _timelines = new();
    private readonly object _lock = new();

    public DateTime Add(SensorReading reading)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(reading.SensorId, out var timeline))
            {
                timeline = new SortedDictionary<DateTime, SensorReading>();
                _timelines[reading.SensorId] = timeline;
            }

            // Key collision strategy: two readings can land on the same tick (batch ingest, fast devices).
            // Instead of overwriting (data loss) or throwing, nudge the key forward by one tick (100 ns)
            // until it is free. Order of arrival is preserved and the shift is imperceptible.
            var key = reading.Timestamp;
            while (timeline.ContainsKey(key))
                key = key.AddTicks(1);

            timeline.Add(key, reading);
            return key;
        }
    }

    public IReadOnlyList<SensorReading> Get(Guid sensorId, DateTime? from, DateTime? to, string? metric)
    {
        lock (_lock)
        {
            if (!_timelines.TryGetValue(sensorId, out var timeline))
                return Array.Empty<SensorReading>();

            // Enumerating a SortedDictionary yields ascending key order.
            return timeline
                .Where(kv => (from == null || kv.Key >= from) && (to == null || kv.Key <= to))
                .Select(kv => kv.Value)
                .Where(r => string.IsNullOrWhiteSpace(metric) || MetricNames.Is(r.MetricName, metric))
                .ToList();
        }
    }
}
