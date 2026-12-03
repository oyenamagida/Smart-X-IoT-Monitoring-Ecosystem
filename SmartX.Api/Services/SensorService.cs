using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class SensorService : ISensorService
{
    private readonly IInMemorySensorStore _store;
    private readonly IDeviceRegistry _registry;

    public SensorService(IInMemorySensorStore store, IDeviceRegistry registry)
    {
        _store = store;
        _registry = registry;
    }

private static bool ValidateLocation(DeploymentLocationDto location, int currentLevel = 0) 
{
//base cases
if(string.IsNullOrWhiteSpace(location.Name))
return false;

if(currentLevel > 3)
return false;

//recursive case
if(location.ParentLocation != null)
{
return ValidateLocation(location.ParentLocation, currentLevel + 1);
}

return true;
}

public async Task<CreateSensorResponseDto> CreateAsync(CreateSensorDto dto)
{
    if (!ValidateLocation(dto.Location))
        throw new ArgumentException("Invalid deployment location.");

    if (string.IsNullOrWhiteSpace(dto.MacAddress))
        throw new ArgumentException("MAC address is required.");

    if (_registry.TryGet(dto.MacAddress, out _))
        throw new ArgumentException($"A sensor with MAC address {dto.MacAddress.Trim()} is already registered.");

    var sensor = new Sensor
    {
        Id = Guid.NewGuid(),
        MacAddress = dto.MacAddress.Trim(),
        Category = dto.Category,
        Location = MapLocation(dto.Location),
        Attachments = new List<SensorAttachment>()
    };

    var folderPath = "uploads";
    Directory.CreateDirectory(folderPath);

    foreach (var file in dto.Attachments)
    {
        var filePath = Path.Combine(folderPath, Guid.NewGuid() + "_" + file.FileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var attachment = new SensorAttachment
        {
            Id = Guid.NewGuid(),
            SensorId = sensor.Id,
            FileName = file.FileName,
            FilePath = filePath
        };

        sensor.Attachments.Add(attachment);
    }

    var saved = await _store.AddAsync(sensor);

    // Make the new device visible to the live dictionary immediately.
    _registry.Register(saved);

    return ToResponse(saved);
}

private DeploymentLocation MapLocation(DeploymentLocationDto dto)
{
    return new DeploymentLocation
    {
        Id = Guid.NewGuid(),
        Name = dto.Name,
        ParentLocation = dto.ParentLocation != null ? MapLocation(dto.ParentLocation) : null
    };
}

private CreateSensorResponseDto ToResponse(Sensor sensor)
{
    return new CreateSensorResponseDto
    {
        Id = sensor.Id,
        MacAddress = sensor.MacAddress,
        Category = sensor.Category,
        RegisteredAt = sensor.RegisteredAt,
        Location = new DeploymentLocationDto
        {
            Name = sensor.Location.Name,
            ParentLocation = null // flattened for response — see note below
        },
        Attachments = sensor.Attachments.Select(a => new AttachmentResponseDto
        {
            FileName = a.FileName,
            Path = a.FilePath ?? string.Empty
        }).ToList()
    };
}

public async Task<CreateSensorResponseDto?> GetByMacAsync(string macAddress)
{

    var sensor = await _store.GetByMacAsync(macAddress);

    if (sensor == null)
        return null;

    return ToResponse(sensor);

}

public async Task<IReadOnlyList<CreateSensorResponseDto>> GetAllAsync()
{

    var sensors = await _store.GetAllAsync();

    return sensors.Select(ToResponse).ToList();

}

}