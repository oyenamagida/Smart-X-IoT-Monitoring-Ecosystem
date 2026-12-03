using System.Diagnostics;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class TelemetryTreeStore : ITelemetryTreeStore
{
    /// <summary>
    /// Composite key: timestamp, then an ever-increasing sequence number. Two readings can land on the exact
    /// same tick (batch ingest), so timestamp alone cannot be the key. The sequence number -- not the reading's
    /// Guid -- breaks the tie, because <see cref="long"/> has true MinValue/MaxValue sentinels to use as a range
    /// query's lower/upper bound; a Guid's default ordering has no such guaranteed sentinel.
    /// </summary>
    private readonly record struct TimelineKey(DateTime Timestamp, long Sequence) : IComparable<TimelineKey>
    {
        public int CompareTo(TimelineKey other)
        {
            var cmp = Timestamp.CompareTo(other.Timestamp);
            return cmp != 0 ? cmp : Sequence.CompareTo(other.Sequence);
        }
    }

    /// <summary>Per-sensor tree + a plain list of the same readings (kept only so the benchmark endpoint has a linear structure to race against) + the lock protecting both.</summary>
    private sealed class SensorIndex
    {
        public readonly AvlTree<TimelineKey, SensorReading> Tree = new();
        public readonly List<SensorReading> Linear = new();
        public readonly ReaderWriterLockSlim Lock = new(LockRecursionPolicy.NoRecursion);
    }

    private readonly Dictionary<Guid, SensorIndex> _indexes = new();
    private readonly object _indexesLock = new();
    private long _sequence;

    private SensorIndex GetOrCreateIndex(Guid sensorId)
    {
        lock (_indexesLock)
        {
            if (!_indexes.TryGetValue(sensorId, out var index))
            {
                index = new SensorIndex();
                _indexes[sensorId] = index;
            }
            return index;
        }
    }

    public void Insert(SensorReading reading)
    {
        var index = GetOrCreateIndex(reading.SensorId);
        var key = new TimelineKey(reading.Timestamp, Interlocked.Increment(ref _sequence));

        // The background worker (live ingest) and HTTP requests (range queries) touch this tree concurrently,
        // so every access goes through the reader/writer lock: inserts take the write lock, queries the read lock.
        index.Lock.EnterWriteLock();
        try
        {
            index.Tree.Insert(key, reading);
            index.Linear.Add(reading);
        }
        finally
        {
            index.Lock.ExitWriteLock();
        }
    }

    private static List<SensorReading> RangeQueryTree(SensorIndex index, DateTime from, DateTime to, string? metric)
    {
        var lower = new TimelineKey(from, long.MinValue);
        var upper = new TimelineKey(to, long.MaxValue);
        var matches = index.Tree.RangeQuery(lower, upper);

        return string.IsNullOrWhiteSpace(metric)
            ? matches
            : matches.Where(r => MetricNames.Is(r.MetricName, metric)).ToList();
    }

    public TelemetryRangeResultDto RangeQuery(Guid sensorId, DateTime from, DateTime to, string? metric)
    {
        var index = GetOrCreateIndex(sensorId);
        var sw = Stopwatch.StartNew();
        List<SensorReading> results;

        index.Lock.EnterReadLock();
        try
        {
            results = RangeQueryTree(index, from, to, metric);
        }
        finally
        {
            index.Lock.ExitReadLock();
        }
        sw.Stop();

        return new TelemetryRangeResultDto
        {
            SensorId = sensorId, From = from, To = to, Metric = metric,
            Count = results.Count, QueryMicroseconds = sw.Elapsed.TotalMicroseconds, Readings = results
        };
    }

    public TelemetryLogPageDto GetLogPage(Guid sensorId, DateTime? from, DateTime? to, string? metric, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 500);

        var index = GetOrCreateIndex(sensorId);
        var effectiveFrom = from ?? DateTime.MinValue;
        var effectiveTo = to ?? DateTime.MaxValue;

        var sw = Stopwatch.StartNew();
        List<SensorReading> all;
        index.Lock.EnterReadLock();
        try
        {
            all = RangeQueryTree(index, effectiveFrom, effectiveTo, metric);
        }
        finally
        {
            index.Lock.ExitReadLock();
        }

        // Newest-first is the natural reading order for a log; the tree itself yields ascending order, so reverse.
        all.Reverse();
        var pageItems = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        sw.Stop();

        return new TelemetryLogPageDto
        {
            SensorId = sensorId, Page = page, PageSize = pageSize, TotalCount = all.Count,
            QueryMicroseconds = sw.Elapsed.TotalMicroseconds, Items = pageItems
        };
    }

    public TelemetryBenchmarkResultDto Benchmark(Guid sensorId, DateTime from, DateTime to, string? metric)
    {
        var index = GetOrCreateIndex(sensorId);

        index.Lock.EnterReadLock();
        try
        {
            var treeSw = Stopwatch.StartNew();
            var treeResults = RangeQueryTree(index, from, to, metric);
            treeSw.Stop();

            // Same filter, same data, but a plain List<T> scan: no pruning, every reading for the sensor is visited.
            var linearSw = Stopwatch.StartNew();
            var linearResults = index.Linear
                .Where(r => r.Timestamp >= from && r.Timestamp <= to)
                .Where(r => string.IsNullOrWhiteSpace(metric) || MetricNames.Is(r.MetricName, metric))
                .OrderBy(r => r.Timestamp)
                .ToList();
            linearSw.Stop();

            return new TelemetryBenchmarkResultDto
            {
                SensorId = sensorId, From = from, To = to, Metric = metric,
                MatchCount = treeResults.Count, TotalReadingsForSensor = index.Linear.Count,
                TreeHeight = index.Tree.Height,
                TreeElapsedMicroseconds = treeSw.Elapsed.TotalMicroseconds,
                LinearScanElapsedMicroseconds = linearSw.Elapsed.TotalMicroseconds
            };
        }
        finally
        {
            index.Lock.ExitReadLock();
        }
    }
}
