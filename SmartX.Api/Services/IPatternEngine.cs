using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class PatternModel
{
    /// <summary>transitions[A][B] = number of occurrences of A that were followed by B within the window.</summary>
    public Dictionary<string, Dictionary<string, int>> Transitions { get; } = new();

    /// <summary>occurrences[A] = how many times A happened (the denominator of the confidence).</summary>
    public Dictionary<string, int> Occurrences { get; } = new();

    public int EventsAnalysed { get; set; }
}

public interface IPatternEngine
{
    PatternModel Build(IReadOnlyList<ActivityEvent> events, TimeSpan window);
}
