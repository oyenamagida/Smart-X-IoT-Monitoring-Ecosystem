using SmartX.Web.Models;

namespace SmartX.Web.Services;

/// <summary>
/// Per-circuit shared state of the Real-Time Command Stream and History module. Pages and components only read from
/// and write to this service, so everything (filter, selected device, feed buffer, command history, connection)
/// survives navigating between pages.
/// </summary>
public interface ILiveStateService
{
    /// <summary>Raised (coalesced, at most a few times a second) whenever any state changed. Subscribe/unsubscribe in the component.</summary>
    event Action? Changed;

    HubConnectionStatus ConnectionStatus { get; }
    bool IsLoading { get; }
    string? LoadError { get; }
    DateTime? LastSyncUtc { get; }

    /// <summary>Opens the shared hub connection (once) and performs the first REST sync. Idempotent.</summary>
    Task StartAsync();

    /// <summary>Re-reads devices, alerts, commands and insights from REST. Single-flight.</summary>
    Task ResyncAsync();

    // --- devices ---
    IReadOnlyList<DeviceStateDto> GetAllDevices();
    /// <summary>Devices to display: all of them, or the ones returned by the last applied filter (live values).</summary>
    IReadOnlyList<DeviceStateDto> GetVisibleDevices();
    DeviceStateDto? GetDevice(string macAddress);
    bool IsFlagged(string macAddress);
    IReadOnlyList<double> GetHistory(string macAddress, string metricName);

    // --- filter ---
    DeviceQuery Filter { get; }
    bool FilterActive { get; }
    DateTime? FilterAppliedAt { get; }
    int? FilterResultCount { get; }
    string? FilterError { get; }
    /// <summary>Stores the query and calls GET api/devices once (the API records it as a search). Empty query clears the filter without calling.</summary>
    Task ApplyFilterAsync(DeviceQuery query, CancellationToken ct = default);
    void ClearFilter();
    /// <summary>Remembers what the user typed without calling the API (the debounced call comes later).</summary>
    void SetSearchText(string? text);

    // --- selection and timeline ---
    string? SelectedMac { get; }
    int TimelineMinutes { get; }
    bool TimelineLoading { get; }
    string? TimelineError { get; }
    string? TimelineMetric { get; }
    IReadOnlyList<SensorReading> GetTimeline();
    Task SelectDeviceAsync(string? macAddress);
    Task SetTimelineMinutesAsync(int minutes);

    // --- alerts, feed, insights, commands ---
    IReadOnlyList<ActiveAlertDto> GetActiveAlerts();
    IReadOnlyList<LiveFeedItem> GetFeed();
    InsightsResponseDto Insights { get; }
    IReadOnlyList<CommandResponseDto> GetCommandHistory();
    QueueStatusDto? QueueStatus { get; }

    Task<ApiResult<CommandResponseDto>> IssueCommandAsync(CommandRequestDto request);
    Task<ApiResult<CommandResponseDto>> UndoLastCommandAsync();
    Task RefreshInsightsAsync();
    Task RefreshQueueAsync(CancellationToken ct = default);
}
