using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly IDeviceService _service;

    public DevicesController(IDeviceService service)
    {
        _service = service;
    }

    /// <summary>Live devices. Filters: category, alertState, search (MAC, location name, metric).</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DeviceStateDto>>> Search([FromQuery] DeviceQueryDto query)
    {
        return Ok(await _service.SearchAsync(query));
    }

    [HttpGet("{mac}")]
    public async Task<ActionResult<DeviceStateDto>> GetByMac(string mac)
    {
        var device = await _service.GetAsync(mac);

        if (device == null)
            return NotFound();

        return Ok(device);
    }
}
