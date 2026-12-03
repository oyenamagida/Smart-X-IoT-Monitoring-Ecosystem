using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/alerts")]
public class AlertsController : ControllerBase
{
    private readonly IDeviceService _service;

    public AlertsController(IDeviceService service)
    {
        _service = service;
    }

    /// <summary>The current unique error / disconnect set (HashSet).</summary>
    [HttpGet("active")]
    public async Task<ActionResult<ActiveAlertsResponseDto>> GetActive()
    {
        return Ok(await _service.GetActiveAlertsAsync());
    }
}
