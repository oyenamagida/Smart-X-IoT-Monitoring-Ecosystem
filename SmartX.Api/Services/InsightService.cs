using System.Globalization;
using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Predictive action / recommendation engine. Combines the pattern model (suggested actions) with the live
/// device and alert state (automated insights that flag problem devices before anyone searches for them).
/// </summary>
public sealed class InsightService : IInsightService
{
    private readonly IActivityLog _log;
    private readonly IPatternEngine _engine;
    private readonly IDeviceRegistry _registry;
    private readonly IActiveAlertStore _alerts;
    private readonly SmartXOptions _options;

    public InsightService(IActivityLog log, IPatternEngine engine, IDeviceRegistry registry,
        IActiveAlertStore alerts, IOptions<SmartXOptions> options)
    {
        _log = log;
        _engine = engine;
        _registry = registry;
        _alerts = alerts;
        _options = options.Value;
    }

    public InsightsResponseDto GetInsights()
    {
        var events = _log.GetAll();
        var window = TimeSpan.FromSeconds(_options.PatternWindowSeconds);
        var model = _engine.Build(events, window);
        var now = DateTime.UtcNow;

        var activeAlerts = ParseActiveAlerts();

        return new InsightsResponseDto
        {
            GeneratedAt = now,
            SuggestedActions = BuildSuggestions(model, events, activeAlerts, window, now),
            Insights = BuildInsights(activeAlerts),
            EventsAnalysed = model.EventsAnalysed,
            TriggersLearned = model.Transitions.Count
        };
    }

    private List<(string Mac, AlertType Type)> ParseActiveAlerts()
    {
        var result = new List<(string, AlertType)>();
        foreach (var key in _alerts.GetAll())
        {
            var parts = key.Split('|');
            if (parts.Length == 2 && Enum.TryParse<AlertType>(parts[1], out var type))
                result.Add((parts[0], type));
        }
        return result;
    }

    private List<SuggestedActionDto> BuildSuggestions(PatternModel model, IReadOnlyList<ActivityEvent> events,
        List<(string Mac, AlertType Type)> activeAlerts, TimeSpan window, DateTime now)
    {
        // Triggers: every alert that is active right now, plus the user's own very recent activity.
        var triggers = new List<(string Key, string Description)>();
        foreach (var (mac, type) in activeAlerts)
            triggers.Add((ActivityKeys.Alert(type, mac), $"{type} on {Label(mac)}"));
        foreach (var e in events.Where(e => e.Type != ActivityType.Alert && now - e.Timestamp <= window))
            triggers.Add((e.Key, e.Description));

        var best = new Dictionary<string, SuggestedActionDto>();

        foreach (var (triggerKey, description) in triggers)
        {
            if (!model.Transitions.TryGetValue(triggerKey, out var next))
                continue;

            var occurrences = model.Occurrences[triggerKey];

            foreach (var (actionKey, count) in next)
            {
                var score = count / (double)occurrences;
                if (count < _options.PatternMinSupport || score < _options.PatternMinConfidence)
                    continue;

                var suggestion = ToSuggestion(actionKey);
                if (suggestion == null)
                    continue;

                suggestion.Score = Math.Round(score, 2);
                suggestion.Observations = count;
                suggestion.Trigger = description;
                suggestion.Reason =
                    $"After \"{description}\" you did \"{suggestion.Action}\" {count} of {occurrences} times " +
                    $"within {(int)window.TotalSeconds}s ({score * 100:0}%).";

                if (!best.TryGetValue(actionKey, out var existing) || suggestion.Score > existing.Score)
                    best[actionKey] = suggestion;
            }
        }

        return best.Values.OrderByDescending(s => s.Score).ThenByDescending(s => s.Observations).ToList();
    }

    private SuggestedActionDto? ToSuggestion(string actionKey)
    {
        if (actionKey.StartsWith(ActivityKeys.SearchPrefix))
        {
            var text = actionKey[ActivityKeys.SearchPrefix.Length..];
            return new SuggestedActionDto
            {
                Action = $"Search for \"{text}\"",
                Kind = SuggestedActionKind.Search,
                SearchText = text
            };
        }

        if (actionKey.StartsWith(ActivityKeys.CommandPrefix))
        {
            var parts = actionKey[ActivityKeys.CommandPrefix.Length..].Split(':', 2);
            if (parts.Length != 2 || !Enum.TryParse<CommandType>(parts[0], out var type))
                return null;

            if (type == CommandType.ShutAll)
                return new SuggestedActionDto { Action = "Shut all valves and actuators", Kind = SuggestedActionKind.Command, CommandType = type };

            // Skip suggestions that would change nothing (e.g. "turn on" a pump that is already on).
            if (_registry.TryGet(parts[1], out var device))
            {
                if (type == CommandType.TurnOn && device.ActuatorState == true) return null;
                if (type == CommandType.TurnOff && device.ActuatorState == false) return null;
            }

            var verb = type switch { CommandType.TurnOn => "Turn on", CommandType.TurnOff => "Turn off", _ => "Toggle" };
            return new SuggestedActionDto
            {
                Action = $"{verb} {Name(parts[1])}",
                Kind = SuggestedActionKind.Command,
                CommandType = type,
                TargetMac = device?.MacAddress ?? parts[1]
            };
        }

        return null;
    }

    private List<InsightDto> BuildInsights(List<(string Mac, AlertType Type)> activeAlerts)
    {
        var insights = new List<InsightDto>();
        var alertSet = activeAlerts.ToHashSet();

        foreach (var (mac, type) in activeAlerts)
        {
            _registry.TryGet(mac, out var device);
            var last = device?.LastReading;

            insights.Add(type switch
            {
                AlertType.Disconnected => new InsightDto
                {
                    Severity = InsightSeverity.Critical, MacAddress = mac, AlertType = type,
                    Title = $"{Name(mac)} is disconnected",
                    Message = $"No data from {Label(mac)} for more than {_options.DisconnectAfterSeconds}s (last seen {device?.LastSeenUtc:u})."
                },
                AlertType.PowerSpike => new InsightDto
                {
                    Severity = InsightSeverity.Critical, MacAddress = mac, AlertType = type,
                    Title = $"Power spike at {Name(mac)}",
                    Message = $"{last?.Value} W exceeds the {_options.PowerSpikeWatts} W limit."
                },
                AlertType.LowMoisture => new InsightDto
                {
                    Severity = InsightSeverity.Critical, MacAddress = mac, AlertType = type,
                    Title = $"Low soil moisture at {Name(mac)}",
                    Message = $"{last?.Value}% is below the {_options.LowMoisturePercent}% minimum."
                },
                _ => new InsightDto
                {
                    Severity = InsightSeverity.Critical, MacAddress = mac, AlertType = type,
                    Title = $"Out-of-range reading at {Name(mac)}",
                    Message = $"{last?.MetricName} reported {last?.Value}, which is physically implausible: check the sensor."
                }
            });
        }

        // Early warnings: still inside limits but heading towards a critical threshold.
        foreach (var device in _registry.GetAll())
        {
            if (device.LatestByMetric.TryGetValue(MetricNames.PowerWattage, out var power)
                && TryDouble(power.Value, out var watts)
                && watts <= _options.PowerSpikeWatts && watts >= _options.PowerSpikeWatts * _options.PowerWarningFraction
                && !alertSet.Contains((device.MacAddress.ToUpperInvariant(), AlertType.PowerSpike)))
            {
                insights.Add(new InsightDto
                {
                    Severity = InsightSeverity.Warning, MacAddress = device.MacAddress,
                    Title = $"{device.LocationName} is close to its power limit",
                    Message = $"{watts} W is above {_options.PowerWarningFraction:P0} of the {_options.PowerSpikeWatts} W limit."
                });
            }

            if (device.LatestByMetric.TryGetValue(MetricNames.SoilMoisture, out var moisture)
                && TryDouble(moisture.Value, out var pct)
                && pct >= _options.LowMoisturePercent && pct < _options.MoistureWarningPercent)
            {
                insights.Add(new InsightDto
                {
                    Severity = InsightSeverity.Warning, MacAddress = device.MacAddress,
                    Title = $"{device.LocationName} moisture is getting low",
                    Message = $"{pct}% is approaching the {_options.LowMoisturePercent}% critical level."
                });
            }
        }

        return insights
            .OrderByDescending(i => i.Severity)
            .ToList();
    }

    private static bool TryDouble(string s, out double v) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);

    private string Name(string mac) =>
        _registry.TryGet(mac, out var d) && !string.IsNullOrEmpty(d.LocationName) ? d.LocationName : mac;

    private string Label(string mac) =>
        _registry.TryGet(mac, out var d) ? $"{d.LocationName} ({d.MacAddress})" : mac;
}
