using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface IDeviceApiClient
{
    /// <summary>GET api/devices. Any non-empty query is recorded by the API as a search.</summary>
    Task<IReadOnlyList<DeviceStateDto>> SearchAsync(DeviceQuery query, CancellationToken ct = default);
    Task<ActiveAlertsResponseDto> GetActiveAlertsAsync(CancellationToken ct = default);
}
