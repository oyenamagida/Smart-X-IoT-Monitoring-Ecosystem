using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>Append-only log of searches, manual commands and alerts. The predictive engine reads it.</summary>
public sealed class ActivityLog : IActivityLog
{
    private readonly List<ActivityEvent> _events = new();
    private readonly object _lock = new();

    public void Record(ActivityEvent evt)
    {
        lock (_lock)
            _events.Add(evt);
    }

    public IReadOnlyList<ActivityEvent> GetAll()
    {
        lock (_lock)
            return _events.OrderBy(e => e.Timestamp).ToList();
    }
}
