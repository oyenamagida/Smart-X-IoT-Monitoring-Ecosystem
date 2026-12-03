using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Live telemetry simulator, hosted inside the API process. It behaves like a fleet of ESP32 devices: it discovers
/// the registered sensors with GET api/sensors and then POSTs readings to POST api/telemetry over real HTTP
/// (it never touches the stores). Set Simulator:Enabled=false to switch it off.
///
/// Behaviour: normal readings every Simulator:IntervalSeconds, occasional anomalies (power spikes, moisture drops),
/// and every Simulator:SilentEverySeconds one random device goes silent for Simulator:SilentForSeconds so the
/// disconnect detection fires. Actuators report the state that was commanded through api/commands.
/// </summary>
public sealed class TelemetrySimulatorService : BackgroundService
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed class SimDevice
    {
        public string Mac = "";
        public SensorCategory Category;
        public string Name = "";
        public double Base;
        public int AnomalyTicks;
        public DateTime SilentUntil = DateTime.MinValue;
    }

    private readonly SimulatorOptions _sim;
    private readonly SmartXOptions _limits;
    private readonly IServer _server;
    private readonly IHostApplicationLifetime _lifetime;
    private readonly ILogger<TelemetrySimulatorService> _logger;
    private readonly Dictionary<string, SimDevice> _devices = new(StringComparer.OrdinalIgnoreCase);

    public TelemetrySimulatorService(IOptions<SimulatorOptions> sim, IOptions<SmartXOptions> limits, IServer server,
        IHostApplicationLifetime lifetime, ILogger<TelemetrySimulatorService> logger)
    {
        _sim = sim.Value;
        _limits = limits.Value;
        _server = server;
        _lifetime = lifetime;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_sim.Enabled)
        {
            _logger.LogInformation("Telemetry simulator is disabled (Simulator:Enabled=false).");
            return;
        }

        // Wait until Kestrel is actually listening, otherwise there is nobody to POST to.
        var started = new TaskCompletionSource();
        using (_lifetime.ApplicationStarted.Register(() => started.TrySetResult()))
        {
            try { await started.Task.WaitAsync(stoppingToken); }
            catch (OperationCanceledException) { return; }
        }

        var baseUrl = ResolveBaseUrl();
        if (baseUrl == null)
        {
            _logger.LogWarning("Simulator could not determine the API address; set Simulator:BaseUrl.");
            return;
        }

        // The simulator only ever talks to this very API, so a dev certificate is accepted when the target is loopback.
        var handler = new HttpClientHandler();
        if (baseUrl.IsLoopback)
            handler.ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator;

        using var http = new HttpClient(handler) { BaseAddress = baseUrl, Timeout = TimeSpan.FromSeconds(10) };
        _logger.LogInformation("Telemetry simulator posting to {Url}", baseUrl);

        var nextSilence = DateTime.UtcNow.AddSeconds(60);
        var tick = 0;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _sim.IntervalSeconds)));

        try
        {
            do
            {
                if (tick++ % 20 == 0)
                    await RefreshDevicesAsync(http, stoppingToken);

                if (DateTime.UtcNow >= nextSilence && _devices.Count > 0)
                {
                    var victim = _devices.Values.ElementAt(Random.Shared.Next(_devices.Count));
                    victim.SilentUntil = DateTime.UtcNow.AddSeconds(_sim.SilentForSeconds);
                    nextSilence = DateTime.UtcNow.AddSeconds(_sim.SilentEverySeconds);
                    _logger.LogInformation("Simulator: {Mac} ({Name}) goes silent for {Seconds}s", victim.Mac, victim.Name, _sim.SilentForSeconds);
                }

                foreach (var device in _devices.Values)
                {
                    if (DateTime.UtcNow < device.SilentUntil)
                        continue;

                    try
                    {
                        await SendAsync(http, device, stoppingToken);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogDebug(ex, "Simulator failed to post for {Mac}", device.Mac);
                    }
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // shutting down
        }
    }

    private Uri? ResolveBaseUrl()
    {
        if (Uri.TryCreate(_sim.BaseUrl, UriKind.Absolute, out var configured))
            return configured;

        var addresses = _server.Features.Get<IServerAddressesFeature>()?.Addresses ?? Array.Empty<string>();
        var chosen = addresses.FirstOrDefault(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                     ?? addresses.FirstOrDefault();
        if (chosen == null)
            return null;

        // Wildcard bindings are not connectable addresses.
        chosen = chosen.Replace("://[::]", "://localhost").Replace("://0.0.0.0", "://localhost")
                       .Replace("://*", "://localhost").Replace("://+", "://localhost");

        return Uri.TryCreate(chosen, UriKind.Absolute, out var uri) ? uri : null;
    }

    private async Task RefreshDevicesAsync(HttpClient http, CancellationToken ct)
    {
        try
        {
            var sensors = await http.GetFromJsonAsync<List<CreateSensorResponseDto>>("api/sensors", Json, ct)
                          ?? new List<CreateSensorResponseDto>();

            foreach (var s in sensors.Where(s => !_devices.ContainsKey(s.MacAddress)))
            {
                var mac = s.MacAddress;
                _devices[mac] = new SimDevice
                {
                    Mac = mac,
                    Category = s.Category,
                    Name = s.Location?.Name ?? mac,
                    Base = s.Category == SensorCategory.PowerConsumption
                        ? 100 + (Math.Abs(mac.GetHashCode()) % 7) * 50
                        : 40 + Random.Shared.Next(0, 25)
                };
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogDebug(ex, "Simulator could not list sensors");
        }
    }

    private async Task SendAsync(HttpClient http, SimDevice d, CancellationToken ct)
    {
        TelemetryReadingDto dto;

        switch (d.Category)
        {
            case SensorCategory.PowerConsumption:
            {
                var value = d.Base + Random.Shared.Next(-10, 11);
                if (d.AnomalyTicks > 0)
                {
                    d.AnomalyTicks--;
                    value = _limits.PowerSpikeWatts + Random.Shared.Next(50, 250);
                }
                else if (Random.Shared.NextDouble() < _sim.AnomalyChance)
                {
                    d.AnomalyTicks = 1; // spike lasts two readings
                    value = _limits.PowerSpikeWatts + Random.Shared.Next(50, 250);
                }

                dto = new TelemetryReadingDto
                {
                    MacAddress = d.Mac, MetricName = MetricNames.PowerWattage, ValueType = TelemetryValueType.Int,
                    Value = ((int)value).ToString(CultureInfo.InvariantCulture)
                };
                break;
            }

            case SensorCategory.Environmental:
            {
                var value = d.Base + Random.Shared.NextDouble() * 6 - 3;
                if (d.AnomalyTicks > 0)
                {
                    d.AnomalyTicks--;
                    value = Random.Shared.Next(8, 18);
                }
                else if (Random.Shared.NextDouble() < _sim.AnomalyChance)
                {
                    d.AnomalyTicks = 3; // dry spell lasts four readings
                    value = Random.Shared.Next(8, 18);
                }

                dto = new TelemetryReadingDto
                {
                    MacAddress = d.Mac, MetricName = MetricNames.SoilMoisture, ValueType = TelemetryValueType.Float,
                    Value = value.ToString("0.0", CultureInfo.InvariantCulture)
                };
                break;
            }

            default: // actuator: report the state that was commanded through the API
            {
                var state = await http.GetFromJsonAsync<DeviceStateDto>($"api/devices/{Uri.EscapeDataString(d.Mac)}", Json, ct);
                var lower = d.Name.ToLowerInvariant();
                var metric = lower.Contains("pump") ? MetricNames.PumpState
                    : lower.Contains("valve") ? MetricNames.ValveState
                    : MetricNames.RelayState;

                dto = new TelemetryReadingDto
                {
                    MacAddress = d.Mac, MetricName = metric, ValueType = TelemetryValueType.Bool,
                    Value = (state?.ActuatorState ?? false).ToString()
                };
                break;
            }
        }

        using var response = await http.PostAsJsonAsync("api/telemetry", dto, Json, ct);
        if (!response.IsSuccessStatusCode)
            _logger.LogDebug("Simulator POST for {Mac} returned {Status}", d.Mac, response.StatusCode);
    }
}
