using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class InMemorySensorStore :IInMemorySensorStore
{

private readonly List<Sensor> _sensors = new();

public Task<Sensor> AddAsync(Sensor sensor)
{

_sensors.Add(sensor);
return Task.FromResult(sensor);

}

public Task<Sensor?> GetByMacAsync(string macAddress)
{

var sensor = _sensors.FirstOrDefault(s => s.MacAddress == macAddress);
return Task.FromResult(sensor);

}

public Task<IReadOnlyList<Sensor>> GetAllAsync()
{

var sensors = _sensors
    .ToList();

return Task.FromResult<IReadOnlyList<Sensor>>(sensors);


}

}