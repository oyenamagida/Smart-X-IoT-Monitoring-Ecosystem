using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Transition-frequency model (a first-order Markov / bigram model over the activity log).
///
/// Algorithm: walk the time-ordered log. For every event A, look ahead at the events that happen within the time
/// window after it; each distinct follow-up event B adds one to transitions[A][B]. Confidence(A -> B) =
/// transitions[A][B] / occurrences[A], i.e. "how often was A followed by B".
///
/// Why this approach: it is explainable (every suggestion can quote its own counts), needs no training step and
/// no external library, updates instantly from a small log, and the nested dictionary gives O(1) lookups when
/// a trigger fires. A heavier model (neural net, HMM) would be unjustified for a few hundred events.
/// </summary>
public sealed class PatternEngine : IPatternEngine
{
    public PatternModel Build(IReadOnlyList<ActivityEvent> events, TimeSpan window)
    {
        var model = new PatternModel { EventsAnalysed = events.Count };

        for (var i = 0; i < events.Count; i++)
        {
            var a = events[i];
            model.Occurrences[a.Key] = model.Occurrences.GetValueOrDefault(a.Key) + 1;

            // Count each distinct follow-up once per occurrence of A so confidence can never exceed 1.
            var seen = new HashSet<string>();

            for (var j = i + 1; j < events.Count && events[j].Timestamp - a.Timestamp <= window; j++)
            {
                var bKey = events[j].Key;
                if (bKey == a.Key || !seen.Add(bKey))
                    continue;

                // Only user-actionable events are interesting as "what happens next".
                if (!bKey.StartsWith(ActivityKeys.CommandPrefix) && !bKey.StartsWith(ActivityKeys.SearchPrefix))
                    continue;

                if (!model.Transitions.TryGetValue(a.Key, out var next))
                {
                    next = new Dictionary<string, int>();
                    model.Transitions[a.Key] = next;
                }
                next[bKey] = next.GetValueOrDefault(bKey) + 1;
            }
        }

        return model;
    }
}
