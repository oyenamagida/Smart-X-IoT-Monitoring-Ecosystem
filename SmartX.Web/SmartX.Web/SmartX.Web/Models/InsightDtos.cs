namespace SmartX.Web.Models;

public class SuggestedActionDto
{
    public string Action { get; set; } = string.Empty;
    public SuggestedActionKind Kind { get; set; }
    public CommandType? CommandType { get; set; }
    public string? TargetMac { get; set; }
    public string? SearchText { get; set; }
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
