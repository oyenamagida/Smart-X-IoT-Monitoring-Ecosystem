using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ISensorService
{

Task<CreateSensorResponseDto> CreateAsync(CreateSensorDto dto);
Task<CreateSensorResponseDto?> GetByMacAsync(string macAddress);
Task<IReadOnlyList<CreateSensorResponseDto>> GetAllAsync();


}