using SmartX.Api.DTOs;

namespace SmartX.Api.Services;

public interface IDeviceService
{
    /// <summary>Filters the live device dictionary. Every call with at least one filter is recorded in the activity log.</summary>
    Task<IReadOnlyList<DeviceStateDto>> SearchAsync(DeviceQueryDto query);
    Task<DeviceStateDto?> GetAsync(string macAddress);
    Task<ActiveAlertsResponseDto> GetActiveAlertsAsync();
}
