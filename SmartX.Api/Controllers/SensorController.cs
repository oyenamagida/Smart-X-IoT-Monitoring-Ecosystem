using Microsoft.AspNetCore.Mvc;
using SmartX.Api.Services;
using SmartX.Api.DTOs;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/sensors")]
public sealed class SensorController : ControllerBase
{
    private readonly ISensorService _service;

    public SensorController(ISensorService sensorService)
    {
        _service = sensorService;
    }

    [HttpPost]
    public async Task<ActionResult<CreateSensorResponseDto>> Create(
        [FromForm] CreateSensorDto dto)
    {
        try
        {
            var result = await _service.CreateAsync(dto);

            return CreatedAtAction(nameof(GetByMac), new { macAddress = result.MacAddress }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("{macAddress}")]
    public async Task<ActionResult<CreateSensorResponseDto>> GetByMac(string macAddress)
    {
        var result = await _service.GetByMacAsync(macAddress);

        if (result == null)
            return NotFound();

        return Ok(result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CreateSensorResponseDto>>> GetAll()
    {
        var result = await _service.GetAllAsync();

        return Ok(result);
    }
}