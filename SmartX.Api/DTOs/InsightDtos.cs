using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public enum SuggestedActionKind
{
    Command,
    Search
}

public enum InsightSeverity
{
    Info,
    Warning,
    Critical
}

public class SuggestedActionDto
{
    /// <summary>Human readable, e.g. "Turn on Pump A".</summary>
    public string Action { get; set; } = string.Empty;
    public SuggestedActionKind Kind { get; set; }

    /// <summary>For Command suggestions: the body to POST to api/commands.</summary>
    public CommandType? CommandType { get; set; }
    public string? TargetMac { get; set; }

    /// <summary>For Search suggestions: the text to send to api/devices?search=.</summary>
    public string? SearchText { get; set; }

    /// <summary>Probability-like score 0..1 (see README: confidence = count(A then B) / count(A)).</summary>
    public double Score { get; set; }
    public int Observations { get; set; }
    public string Trigger { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public class InsightDto
{
    public InsightSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? MacAddress { get; set; }
    public AlertType? AlertType { get; set; }
}

public class InsightsResponseDto
{
    public DateTime GeneratedAt { get; set; }
    public List<SuggestedActionDto> SuggestedActions { get; set; } = new();
    public List<InsightDto> Insights { get; set; } = new();
    public int EventsAnalysed { get; set; }
    public int TriggersLearned { get; set; }
}
