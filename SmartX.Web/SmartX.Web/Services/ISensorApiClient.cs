using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface ISensorApiClient
{
    Task<ApiResult<CreateSensorResponseDto>> CreateAsync(SensorRegistrationFormModel form);
    Task<CreateSensorResponseDto?> GetByMacAsync(string macAddress);
    Task<IReadOnlyList<CreateSensorResponseDto>> GetAllAsync();
}

// Thin wrapper so pages can distinguish "400 with a validation message" from
// a real exception/transport failure without try/catch littering every page.
public record ApiResult<T>(bool Success, T? Value, string? Error);
