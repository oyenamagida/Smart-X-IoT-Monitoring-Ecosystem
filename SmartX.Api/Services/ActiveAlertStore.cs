using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class ActiveAlertStore : IActiveAlertStore
{
    // WHY HashSet<string>: the set holds each unique "MAC|AlertType" at most once. HashSet.Add returns false for a
    // duplicate, so "is this a new alert?" and "remember it" are one atomic O(1) step. That is how a repeated
    // disconnect (or a spike that keeps spiking) can never be processed twice for the same device.
    private readonly HashSet<string> _active = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _lock = new();

    public bool TryRaise(string macAddress, AlertType type)
    {
        lock (_lock)
            return _active.Add(AlertRules.Key(macAddress, type));
    }

    public bool Clear(string macAddress, AlertType type)
    {
        lock (_lock)
            return _active.Remove(AlertRules.Key(macAddress, type));
    }

    public bool IsActive(string macAddress, AlertType type)
    {
        lock (_lock)
            return _active.Contains(AlertRules.Key(macAddress, type));
    }

    public IReadOnlyList<string> GetAll()
    {
        lock (_lock)
            return _active.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
    }
}
