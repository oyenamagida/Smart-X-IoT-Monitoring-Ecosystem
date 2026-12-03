using Microsoft.Extensions.Options;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public sealed class LiveStateService : ILiveStateService, IDisposable
{
    private readonly ITelemetryHubService _hub;
    private readonly IDeviceApiClient _deviceApi;
    private readonly ICommandApiClient _commandApi;
    private readonly IInsightApiClient _insightApi;
    private readonly ITelemetryApiClient _telemetryApi;
    private readonly LiveOptions _options;
    private readonly ILogger<LiveStateService> _logger;

    // All shared collections are mutated from hub threads and read from the render thread: every access is under _gate,
    // and getters hand out copies so a render can never see a collection change under it.
    private readonly object _gate = new();
    private readonly Dictionary<string, DeviceStateDto> _devices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ActiveAlertDto> _alerts = new(StringComparer.OrdinalIgnoreCase); // keyed MAC|type: no duplicate rows
    private readonly LinkedList<LiveFeedItem> _feed = new();                                              // newest first, capped
    private readonly List<CommandResponseDto> _commands = new();
    private readonly Dictionary<string, Queue<double>> _history = new(StringComparer.OrdinalIgnoreCase);   // "mac|metric" -> last N values
    private readonly HashSet<string> _flagged = new(StringComparer.OrdinalIgnoreCase);
    private List<SensorReading> _timeline = new();
    private HashSet<string>? _filterMacs;

    private readonly SemaphoreSlim _syncGate = new(1, 1);
    private int _started;
    private int _changedPending;
    private int _timelineVersion;
    private DateTime _lastDeviceSyncUtc = DateTime.MinValue;
    private DateTime _lastSyncStartUtc = DateTime.MinValue;
    private bool _disposed;

    public event Action? Changed;

    public LiveStateService(ITelemetryHubService hub, IDeviceApiClient deviceApi, ICommandApiClient commandApi,
        IInsightApiClient insightApi, ITelemetryApiClient telemetryApi, IOptions<LiveOptions> options,
        ILogger<LiveStateService> logger)
    {
        _hub = hub;
        _deviceApi = deviceApi;
        _commandApi = commandApi;
        _insightApi = insightApi;
        _telemetryApi = telemetryApi;
        _options = options.Value;
        _logger = logger;
        TimelineMinutes = _options.TimelineMinutes;

        // Subscribed once, for the life of the circuit (unsubscribed in Dispose).
        _hub.StatusChanged += OnStatusChanged;
        _hub.Connected += OnHubConnected;
        _hub.ReadingReceived += OnReading;
        _hub.AlertRaised += OnAlertRaised;
        _hub.AlertCleared += OnAlertCleared;
        _hub.DeviceConnected += OnDeviceConnected;
        _hub.DeviceDisconnected += OnDeviceDisconnected;
        _hub.CommandExecuted += OnCommandExecuted;
        _hub.CommandUndone += OnCommandUndone;
        _hub.InsightsUpdated += OnInsightsUpdated;
    }

    // ------------------------------------------------------------------ status

    public HubConnectionStatus ConnectionStatus => _hub.Status;
    public bool IsLoading { get; private set; }
    public string? LoadError { get; private set; }
    public DateTime? LastSyncUtc { get; private set; }
    public InsightsResponseDto Insights { get; private set; } = new();
    public QueueStatusDto? QueueStatus { get; private set; }

    public async Task StartAsync()
    {
        if (Interlocked.Exchange(ref _started, 1) == 1)
            return;   // layout re-renders and page visits must not start anything twice

        await _hub.EnsureStartedAsync();   // returns immediately; connecting (and retrying) happens in the background
        await ResyncAsync();
    }

    private void OnStatusChanged(HubConnectionStatus status) => RaiseChanged();

    private void OnHubConnected()
    {
        // First connect and every automatic reconnect: events may have been missed, so re-read from REST.
        _ = ResyncSafelyAsync();
    }

    private async Task ResyncSafelyAsync()
    {
        try { await ResyncAsync(); }
        catch (Exception ex) { _logger.LogWarning(ex, "Resync failed"); }
    }

    public async Task ResyncAsync()
    {
        // Single-flight: if a sync is already running (or ran a moment ago), do not pile another on top.
        if (!await _syncGate.WaitAsync(0))
            return;

        try
        {
            if ((DateTime.UtcNow - _lastSyncStartUtc) < TimeSpan.FromSeconds(1.5) && LastSyncUtc is not null && LoadError is null)
                return;
            _lastSyncStartUtc = DateTime.UtcNow;

            IsLoading = true;
            RaiseChanged();

            // An empty query: the API does not record this as a search.
            var devicesTask = _deviceApi.SearchAsync(new DeviceQuery());
            var alertsTask = _deviceApi.GetActiveAlertsAsync();
            var commandsTask = _commandApi.GetHistoryAsync();
            var insightsTask = _insightApi.GetAsync();
            var queueTask = _telemetryApi.GetQueueStatusAsync();

            await Task.WhenAll(devicesTask, alertsTask, commandsTask, insightsTask, queueTask);

            lock (_gate)
            {
                _devices.Clear();
                foreach (var d in devicesTask.Result)
                    _devices[d.MacAddress] = d;

                _alerts.Clear();
                foreach (var a in alertsTask.Result.Alerts)
                    _alerts[a.Key] = a;

                _commands.Clear();
                _commands.AddRange(commandsTask.Result);

                Insights = insightsTask.Result;
                RebuildFlagged();
                QueueStatus = queueTask.Result;
                LastSyncUtc = DateTime.UtcNow;
                LoadError = null;
                _lastDeviceSyncUtc = DateTime.UtcNow;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            LoadError = $"Could not load data from the API: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
            _syncGate.Release();
            RaiseChanged();
        }

        // Keep the selected device's chart in step with the re-synced data.
        if (SelectedMac is not null && LoadError is null)
            await LoadTimelineAsync(SelectedMac);
    }

    // ------------------------------------------------------------------ devices

    public IReadOnlyList<DeviceStateDto> GetAllDevices()
    {
        lock (_gate)
            return Sorted(_devices.Values).ToList();
    }

    public IReadOnlyList<DeviceStateDto> GetVisibleDevices()
    {
        lock (_gate)
        {
            IEnumerable<DeviceStateDto> devices = _devices.Values;
            if (_filterMacs is not null)
                devices = devices.Where(d => _filterMacs.Contains(d.MacAddress));
            return Sorted(devices).ToList();
        }
    }

    // Problem devices first (critical, disconnected, flagged by the engine), then by category and name.
    private IEnumerable<DeviceStateDto> Sorted(IEnumerable<DeviceStateDto> devices) =>
        devices
            .Select(d => d.Clone())
            .OrderBy(d => d.AlertState == AlertState.Critical ? 0 : d.AlertState == AlertState.Disconnected ? 1 : _flagged.Contains(d.MacAddress) ? 2 : 3)
            .ThenBy(d => d.Category)
            .ThenBy(d => d.Location, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.MacAddress, StringComparer.OrdinalIgnoreCase);

    public DeviceStateDto? GetDevice(string macAddress)
    {
        lock (_gate)
            return _devices.TryGetValue(macAddress, out var d) ? d.Clone() : null;
    }

    public bool IsFlagged(string macAddress)
    {
        lock (_gate)
            return _flagged.Contains(macAddress);
    }

    public IReadOnlyList<double> GetHistory(string macAddress, string metricName)
    {
        lock (_gate)
            return _history.TryGetValue(HistoryKey(macAddress, metricName), out var q) ? q.ToList() : Array.Empty<double>();
    }

    private static string HistoryKey(string mac, string metric) => $"{mac}|{metric}";

    private void RebuildFlagged()
    {
        _flagged.Clear();
        foreach (var i in Insights.Insights.Where(i => !string.IsNullOrEmpty(i.MacAddress) && i.Severity != InsightSeverity.Info))
            _flagged.Add(i.MacAddress!);
    }

    // ------------------------------------------------------------------ filter

    private DeviceQuery _filter = new();
    public DeviceQuery Filter
    {
        get
        {
            lock (_gate)
                return new DeviceQuery { Search = _filter.Search, Category = _filter.Category, AlertState = _filter.AlertState };
        }
    }

    public bool FilterActive => _filterMacs is not null;
    public DateTime? FilterAppliedAt { get; private set; }
    public int? FilterResultCount { get; private set; }
    public string? FilterError { get; private set; }

    public void SetSearchText(string? text)
    {
        lock (_gate)
            _filter.Search = text;
    }

    public async Task ApplyFilterAsync(DeviceQuery query, CancellationToken ct = default)
    {
        lock (_gate)
            _filter = new DeviceQuery { Search = query.Search, Category = query.Category, AlertState = query.AlertState };

        if (query.IsEmpty)
        {
            ClearFilter();   // nothing to ask the API: an empty query is not a search
            return;
        }

        try
        {
            var results = await _deviceApi.SearchAsync(query, ct);

            lock (_gate)
            {
                _filterMacs = new HashSet<string>(results.Select(r => r.MacAddress), StringComparer.OrdinalIgnoreCase);
                foreach (var r in results.Where(r => !_devices.ContainsKey(r.MacAddress)))
                    _devices[r.MacAddress] = r;

                FilterAppliedAt = DateTime.UtcNow;
                FilterResultCount = results.Count;
                FilterError = null;
            }
        }
        catch (OperationCanceledException)
        {
            return;   // superseded by a newer keystroke
        }
        catch (HttpRequestException ex)
        {
            FilterError = $"Search failed: {ex.Message}";
        }

        RaiseChanged();
    }

    public void ClearFilter()
    {
        lock (_gate)
        {
            _filter = new DeviceQuery();
            _filterMacs = null;
            FilterAppliedAt = null;
            FilterResultCount = null;
            FilterError = null;
        }
        RaiseChanged();
    }

    // ------------------------------------------------------------------ selection + timeline

    public string? SelectedMac { get; private set; }
    public int TimelineMinutes { get; private set; }
    public bool TimelineLoading { get; private set; }
    public string? TimelineError { get; private set; }
    public string? TimelineMetric { get; private set; }

    public IReadOnlyList<SensorReading> GetTimeline()
    {
        lock (_gate)
            return _timeline.ToList();
    }

    public async Task SelectDeviceAsync(string? macAddress)
    {
        lock (_gate)
        {
            SelectedMac = macAddress;
            _timeline = new List<SensorReading>();
            TimelineError = null;
            TimelineMetric = null;
            if (TimelineMinutes == 0)
                TimelineMinutes = _options.TimelineMinutes;
        }

        RaiseChanged();

        if (macAddress is not null)
            await LoadTimelineAsync(macAddress);
    }

    public async Task SetTimelineMinutesAsync(int minutes)
    {
        TimelineMinutes = minutes;
        if (SelectedMac is not null)
            await LoadTimelineAsync(SelectedMac);
        else
            RaiseChanged();
    }

    private async Task LoadTimelineAsync(string mac)
    {
        DeviceStateDto? device;
        int version;
        lock (_gate)
        {
            _devices.TryGetValue(mac, out device);
            version = ++_timelineVersion;
            TimelineLoading = true;
            TimelineError = null;
        }
        RaiseChanged();

        if (device is null)
        {
            TimelineLoading = false;
            TimelineError = "Device not found.";
            RaiseChanged();
            return;
        }

        var metric = device.LastReading?.MetricName ?? device.LatestMetrics.Keys.FirstOrDefault();
        var minutes = TimelineMinutes == 0 ? _options.TimelineMinutes : TimelineMinutes;

        try
        {
            var from = DateTime.UtcNow.AddMinutes(-minutes);
            var readings = await _telemetryApi.GetTimelineAsync(device.SensorId, from, null, metric);

            lock (_gate)
            {
                if (version != _timelineVersion)
                    return;   // the user selected another device meanwhile

                if (readings is null)
                {
                    TimelineError = "The API does not know this sensor.";
                }
                else
                {
                    TimelineMetric = metric;
                    _timeline = readings.TakeLast(_options.TimelineMaxPoints).ToList();
                }
            }
        }
        catch (HttpRequestException ex)
        {
            TimelineError = $"Could not load the timeline: {ex.Message}";
        }
        finally
        {
            lock (_gate)
            {
                if (version == _timelineVersion)
                    TimelineLoading = false;
            }
            RaiseChanged();
        }
    }

    // ------------------------------------------------------------------ alerts, feed, commands

    public IReadOnlyList<ActiveAlertDto> GetActiveAlerts()
    {
        lock (_gate)
            return _alerts.Values.OrderBy(a => a.AlertType == AlertType.Disconnected ? 1 : 0)
                .ThenBy(a => a.MacAddress, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public IReadOnlyList<LiveFeedItem> GetFeed()
    {
        lock (_gate)
            return _feed.ToList();
    }

    public IReadOnlyList<CommandResponseDto> GetCommandHistory()
    {
        lock (_gate)
            return _commands.OrderByDescending(c => c.IssuedAt).ToList();
    }

    public async Task<ApiResult<CommandResponseDto>> IssueCommandAsync(CommandRequestDto request)
    {
        var result = await _commandApi.IssueAsync(request);

        // Normally the UI changes when the hub's commandExecuted event arrives. Only when the hub is down is the REST
        // response used so the user is not left looking at stale state.
        if (result.Success && result.Value is not null && _hub.Status != HubConnectionStatus.Connected)
            ApplyCommand(result.Value, undone: false);

        return result;
    }

    public async Task<ApiResult<CommandResponseDto>> UndoLastCommandAsync()
    {
        var result = await _commandApi.UndoAsync();

        if (result.Success && result.Value is not null && _hub.Status != HubConnectionStatus.Connected)
            ApplyCommand(result.Value, undone: true);

        return result;
    }

    public async Task RefreshInsightsAsync()
    {
        try
        {
            var insights = await _insightApi.GetAsync();
            lock (_gate)
            {
                Insights = insights;
                RebuildFlagged();
            }
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("Could not refresh insights: {Message}", ex.Message);
        }
        RaiseChanged();
    }

    public async Task RefreshQueueAsync(CancellationToken ct = default)
    {
        try
        {
            var status = await _telemetryApi.GetQueueStatusAsync(ct);
            QueueStatus = status;
            RaiseChanged();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            // The connection indicator already tells the user the API is unreachable.
        }
    }

    // ------------------------------------------------------------------ hub event handlers

    private void OnReading(ReadingEventDto e)
    {
        var needDeviceSync = false;

        lock (_gate)
        {
            string name = e.MacAddress;

            if (_devices.TryGetValue(e.MacAddress, out var d))
            {
                name = string.IsNullOrEmpty(d.Location) ? d.MacAddress : d.Location;
                d.LastReading = new SensorReading
                {
                    Id = e.ReadingId, SensorId = e.SensorId, Timestamp = e.Timestamp,
                    MetricName = e.MetricName, ValueType = e.ValueType, Value = e.Value
                };
                d.LatestMetrics[e.MetricName] = e.Value;
                d.LastSeen = e.Timestamp;
                d.AlertState = e.AlertState;

                if (d.IsActuator && e.ValueType == TelemetryValueType.Bool && bool.TryParse(e.Value, out var on))
                    d.ActuatorState = on;
            }
            else
            {
                // A device we have never listed (registered after the last sync): fetch the list again, throttled.
                needDeviceSync = (DateTime.UtcNow - _lastDeviceSyncUtc) > TimeSpan.FromSeconds(10);
                if (needDeviceSync)
                    _lastDeviceSyncUtc = DateTime.UtcNow;
            }

            if (MetricFormat.TryNumber(e.Value, out var number))
            {
                var key = HistoryKey(e.MacAddress, e.MetricName);
                if (!_history.TryGetValue(key, out var q))
                    _history[key] = q = new Queue<double>();
                q.Enqueue(number);
                while (q.Count > _options.SparklinePoints)
                    q.Dequeue();
            }

            AddFeed(new LiveFeedItem
            {
                Time = e.Timestamp,
                Kind = e.WasCritical ? FeedKind.Critical : FeedKind.Reading,
                MacAddress = e.MacAddress,
                DeviceName = name,
                Text = e.WasCritical
                    ? $"CRITICAL {MetricFormat.Label(e.MetricName)} {MetricFormat.Format(e.MetricName, e.Value)} (priority queue)"
                    : $"{MetricFormat.Label(e.MetricName)} {MetricFormat.Format(e.MetricName, e.Value)}"
            });

            // Keep the selected device's chart growing live, without re-fetching.
            if (SelectedMac is not null && string.Equals(SelectedMac, e.MacAddress, StringComparison.OrdinalIgnoreCase)
                && string.Equals(TimelineMetric, e.MetricName, StringComparison.OrdinalIgnoreCase))
            {
                _timeline.Add(new SensorReading
                {
                    Id = e.ReadingId, SensorId = e.SensorId, Timestamp = e.Timestamp,
                    MetricName = e.MetricName, ValueType = e.ValueType, Value = e.Value
                });
                if (_timeline.Count > _options.TimelineMaxPoints)
                    _timeline.RemoveRange(0, _timeline.Count - _options.TimelineMaxPoints);
            }
        }

        if (needDeviceSync)
            _ = ResyncSafelyAsync();

        RaiseChanged();
    }

    private void OnAlertRaised(AlertEventDto e)
    {
        lock (_gate)
        {
            var key = AlertKey(e.MacAddress, e.AlertType);
            // Keyed by MAC + type, so a repeated event can never create a second row for the same device and error.
            _alerts[key] = new ActiveAlertDto { Key = key, MacAddress = e.MacAddress.ToUpperInvariant(), AlertType = e.AlertType };

            if (_devices.TryGetValue(e.MacAddress, out var d))
            {
                if (!d.ActiveAlerts.Contains(e.AlertType))
                    d.ActiveAlerts.Add(e.AlertType);
                d.AlertState = StateFromAlerts(d);
            }
        }
        RaiseChanged();
    }

    private void OnAlertCleared(AlertEventDto e)
    {
        lock (_gate)
        {
            var wasActive = _alerts.Remove(AlertKey(e.MacAddress, e.AlertType));

            if (_devices.TryGetValue(e.MacAddress, out var d))
            {
                d.ActiveAlerts.Remove(e.AlertType);
                d.AlertState = StateFromAlerts(d);

                // The disconnect case is reported by deviceConnected, so only other alert types get a row here.
                if (wasActive && e.AlertType != AlertType.Disconnected)
                    AddFeed(new LiveFeedItem
                    {
                        Time = e.Timestamp, Kind = FeedKind.AlertCleared, MacAddress = e.MacAddress,
                        DeviceName = NameOf(d), Text = $"{e.AlertType} cleared"
                    });
            }
        }
        RaiseChanged();
    }

    private void OnDeviceDisconnected(DeviceConnectionEventDto e)
    {
        lock (_gate)
        {
            var key = AlertKey(e.MacAddress, AlertType.Disconnected);
            var alreadyKnown = _alerts.ContainsKey(key);
            _alerts[key] = new ActiveAlertDto { Key = key, MacAddress = e.MacAddress.ToUpperInvariant(), AlertType = AlertType.Disconnected };

            if (_devices.TryGetValue(e.MacAddress, out var d))
            {
                if (!d.ActiveAlerts.Contains(AlertType.Disconnected))
                    d.ActiveAlerts.Add(AlertType.Disconnected);
                d.AlertState = AlertState.Disconnected;
                d.LastSeen = e.LastSeen ?? d.LastSeen;

                if (!alreadyKnown)   // one feed row per outage, even if the event (and alertRaised) both arrive
                    AddFeed(new LiveFeedItem
                    {
                        Time = e.Timestamp, Kind = FeedKind.Disconnected, MacAddress = e.MacAddress,
                        DeviceName = NameOf(d), Text = "Disconnected: no data received"
                    });
            }
        }
        RaiseChanged();
    }

    private void OnDeviceConnected(DeviceConnectionEventDto e)
    {
        lock (_gate)
        {
            var wasDisconnected = _alerts.Remove(AlertKey(e.MacAddress, AlertType.Disconnected));

            if (_devices.TryGetValue(e.MacAddress, out var d))
            {
                d.ActiveAlerts.Remove(AlertType.Disconnected);
                d.AlertState = StateFromAlerts(d);

                if (wasDisconnected)
                    AddFeed(new LiveFeedItem
                    {
                        Time = e.Timestamp, Kind = FeedKind.Connected, MacAddress = e.MacAddress,
                        DeviceName = NameOf(d), Text = "Reconnected: reporting again"
                    });
            }
        }
        RaiseChanged();
    }

    private void OnCommandExecuted(CommandResponseDto c) => ApplyCommand(c, undone: false);
    private void OnCommandUndone(CommandResponseDto c) => ApplyCommand(c, undone: true);

    private void ApplyCommand(CommandResponseDto c, bool undone)
    {
        lock (_gate)
        {
            // Upsert by id: an undo replaces the executed entry with the same command marked undone.
            var index = _commands.FindIndex(x => x.Id == c.Id);
            if (index >= 0) _commands[index] = c; else _commands.Add(c);

            // The actuator state the command left behind: new states when executed, previous states when undone.
            var states = undone ? c.PreviousStates : c.NewStates;
            foreach (var (mac, state) in states)
            {
                if (_devices.TryGetValue(mac, out var d))
                    d.ActuatorState = state;
            }

            var targetName = c.TargetMac is not null && _devices.TryGetValue(c.TargetMac, out var target)
                ? NameOf(target)
                : "all actuators";

            AddFeed(new LiveFeedItem
            {
                Time = DateTime.UtcNow,
                Kind = undone ? FeedKind.Undo : FeedKind.Command,
                MacAddress = c.TargetMac ?? string.Empty,
                DeviceName = targetName,
                Text = (undone ? "Undid " : "") + $"{c.Type} on {targetName}"
            });
        }
        RaiseChanged();
    }

    private void OnInsightsUpdated(InsightsResponseDto insights)
    {
        lock (_gate)
        {
            Insights = insights;
            RebuildFlagged();
        }
        RaiseChanged();
    }

    // ------------------------------------------------------------------ helpers

    private static string AlertKey(string mac, AlertType type) => $"{mac.ToUpperInvariant()}|{type}";

    private static string NameOf(DeviceStateDto d) => string.IsNullOrEmpty(d.Location) ? d.MacAddress : d.Location;

    private static AlertState StateFromAlerts(DeviceStateDto d) =>
        d.ActiveAlerts.Contains(AlertType.Disconnected) ? AlertState.Disconnected
        : d.ActiveAlerts.Count > 0 ? AlertState.Critical
        : AlertState.Normal;

    // Call inside the lock. Newest first; the buffer never grows past FeedCapacity.
    private void AddFeed(LiveFeedItem item)
    {
        _feed.AddFirst(item);
        while (_feed.Count > _options.FeedCapacity)
            _feed.RemoveLast();
    }

    // Many hub events can arrive per second; notify subscribers at most about every 150 ms.
    private void RaiseChanged()
    {
        if (_disposed || Interlocked.Exchange(ref _changedPending, 1) == 1)
            return;

        _ = Task.Run(async () =>
        {
            await Task.Delay(150);
            Interlocked.Exchange(ref _changedPending, 0);
            if (_disposed) return;

            var handlers = Changed;
            if (handlers is null) return;
            foreach (var h in handlers.GetInvocationList().Cast<Action>())
            {
                try { h(); } catch (Exception ex) { _logger.LogDebug(ex, "Changed subscriber failed"); }
            }
        });
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        _hub.StatusChanged -= OnStatusChanged;
        _hub.Connected -= OnHubConnected;
        _hub.ReadingReceived -= OnReading;
        _hub.AlertRaised -= OnAlertRaised;
        _hub.AlertCleared -= OnAlertCleared;
        _hub.DeviceConnected -= OnDeviceConnected;
        _hub.DeviceDisconnected -= OnDeviceDisconnected;
        _hub.CommandExecuted -= OnCommandExecuted;
        _hub.CommandUndone -= OnCommandUndone;
        _hub.InsightsUpdated -= OnInsightsUpdated;

        _syncGate.Dispose();
    }
}
