using SmartX.Api.Models;
using SmartX.Api.DTOs;


namespace SmartX.Api.Services;

public interface IInMemorySensorStore
{
    Task<Sensor> AddAsync(Sensor sensor);
    Task<Sensor?> GetByMacAsync(string macAddress);
    Task<IReadOnlyList<Sensor>> GetAllAsync();
}