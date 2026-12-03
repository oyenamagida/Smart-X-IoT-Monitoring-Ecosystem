using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.Options;
using SmartX.Web.Models;
using System.Text.Json.Serialization;

namespace SmartX.Web.Services;

public sealed class TelemetryHubService : ITelemetryHubService
{
    private static readonly TimeSpan[] InitialRetryDelays =
    {
        TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)
    };

    private readonly string _hubUrl;
    private readonly ILogger<TelemetryHubService> _logger;
    private readonly SemaphoreSlim _startGate = new(1, 1);
    private readonly CancellationTokenSource _cts = new();

    private HubConnection? _connection;
    private Task? _connectLoop;
    private bool _disposed;

    public HubConnectionStatus Status { get; private set; } = HubConnectionStatus.Disconnected;

    public event Action<HubConnectionStatus>? StatusChanged;
    public event Action? Connected;
    public event Action<ReadingEventDto>? ReadingReceived;
    public event Action<AlertEventDto>? AlertRaised;
    public event Action<AlertEventDto>? AlertCleared;
    public event Action<DeviceConnectionEventDto>? DeviceConnected;
    public event Action<DeviceConnectionEventDto>? DeviceDisconnected;
    public event Action<CommandResponseDto>? CommandExecuted;
    public event Action<CommandResponseDto>? CommandUndone;
    public event Action<InsightsResponseDto>? InsightsUpdated;
    public event Action<TopologyChangedEventDto>? TopologyChanged;

    public TelemetryHubService(IConfiguration configuration, ILogger<TelemetryHubService> logger)
    {
        _logger = logger;

        // Hub URL comes from configuration; fall back to <BaseUrl>/hubs/telemetry.
        var baseUrl = configuration["SmartXApi:BaseUrl"] ?? "http://localhost:5181";
        _hubUrl = configuration["SmartXApi:HubUrl"]
                  ?? new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), "hubs/telemetry").ToString();
    }

    public async Task EnsureStartedAsync()
    {
        await _startGate.WaitAsync();
        try
        {
            if (_disposed || _connection is not null)
                return;   // one connection per circuit, never a second one

            _connection = BuildConnection();
            _connectLoop = Task.Run(() => ConnectWithRetryAsync(_connection, _cts.Token));
        }
        finally
        {
            _startGate.Release();
        }
    }

    private HubConnection BuildConnection()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(_hubUrl)
            .WithAutomaticReconnect()   // retries after 0s, 2s, 10s and 30s
            // The API serialises enums as strings.
            .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
            .Build();

        // Each handler is registered exactly once, here, for the lifetime of the connection.
        connection.On<ReadingEventDto>(HubEvents.ReadingReceived, e => Raise(ReadingReceived, e));
        connection.On<AlertEventDto>(HubEvents.AlertRaised, e => Raise(AlertRaised, e));
        connection.On<AlertEventDto>(HubEvents.AlertCleared, e => Raise(AlertCleared, e));
        connection.On<DeviceConnectionEventDto>(HubEvents.DeviceConnected, e => Raise(DeviceConnected, e));
        connection.On<DeviceConnectionEventDto>(HubEvents.DeviceDisconnected, e => Raise(DeviceDisconnected, e));
        connection.On<CommandResponseDto>(HubEvents.CommandExecuted, e => Raise(CommandExecuted, e));
        connection.On<CommandResponseDto>(HubEvents.CommandUndone, e => Raise(CommandUndone, e));
        connection.On<InsightsResponseDto>(HubEvents.InsightsUpdated, e => Raise(InsightsUpdated, e));
        connection.On<TopologyChangedEventDto>(HubEvents.TopologyChanged, e => Raise(TopologyChanged, e));

        connection.Reconnecting += _ =>
        {
            SetStatus(HubConnectionStatus.Reconnecting);
            return Task.CompletedTask;
        };

        connection.Reconnected += _ =>
        {
            SetStatus(HubConnectionStatus.Connected);
            SafeInvoke(Connected);   // callers re-sync state from REST
            return Task.CompletedTask;
        };

        connection.Closed += _ =>
        {
            // Automatic reconnect gave up (or the circuit is closing): go back to the retry loop.
            if (_disposed)
                return Task.CompletedTask;

            SetStatus(HubConnectionStatus.Disconnected);
            _connectLoop = Task.Run(() => ConnectWithRetryAsync(connection, _cts.Token));
            return Task.CompletedTask;
        };

        return connection;
    }

    // HubConnection.StartAsync does not retry an initial failure (e.g. the API is not up yet), so retry here.
    private async Task ConnectWithRetryAsync(HubConnection connection, CancellationToken ct)
    {
        var attempt = 0;

        while (!ct.IsCancellationRequested)
        {
            SetStatus(HubConnectionStatus.Connecting);
            try
            {
                await connection.StartAsync(ct);
                SetStatus(HubConnectionStatus.Connected);
                SafeInvoke(Connected);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning("SignalR connect failed ({Message}); retrying", ex.Message);
                SetStatus(HubConnectionStatus.Disconnected);
            }

            var delay = InitialRetryDelays[Math.Min(attempt++, InitialRetryDelays.Length - 1)];
            try
            {
                await Task.Delay(delay, ct);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private void SetStatus(HubConnectionStatus status)
    {
        if (_disposed || Status == status)
            return;

        Status = status;
        SafeInvoke(StatusChanged, status);
    }

    private void Raise<T>(Action<T>? handlers, T payload) => SafeInvoke(handlers, payload);

    // A faulty subscriber must never break the connection or the other subscribers.
    private void SafeInvoke(Action? handlers)
    {
        if (handlers is null) return;
        foreach (var h in handlers.GetInvocationList().Cast<Action>())
        {
            try { h(); } catch (Exception ex) { _logger.LogWarning(ex, "Hub subscriber failed"); }
        }
    }

    private void SafeInvoke<T>(Action<T>? handlers, T payload)
    {
        if (handlers is null) return;
        foreach (var h in handlers.GetInvocationList().Cast<Action<T>>())
        {
            try { h(payload); } catch (Exception ex) { _logger.LogWarning(ex, "Hub subscriber failed"); }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;

        _disposed = true;
        _cts.Cancel();

        if (_connection is not null)
        {
            try { await _connection.StopAsync(); } catch { /* shutting down */ }
            await _connection.DisposeAsync();
            _connection = null;
        }

        _cts.Dispose();
        _startGate.Dispose();
    }
}
