using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface IActiveAlertStore
{
    /// <summary>True when the alert was newly raised; false when it was already active (duplicate, ignore it).</summary>
    bool TryRaise(string macAddress, AlertType type);

    /// <summary>True when an active alert was removed (recovery).</summary>
    bool Clear(string macAddress, AlertType type);

    bool IsActive(string macAddress, AlertType type);
    IReadOnlyList<string> GetAll();
}
