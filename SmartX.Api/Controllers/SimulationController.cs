using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

/// <summary>Demo / test helpers. Not part of the frontend contract.</summary>
[ApiController]
[Route("api/simulation")]
public class SimulationController : ControllerBase
{
    private readonly ISimulationService _simulation;
    private readonly ITelemetryService _telemetry;

    public SimulationController(ISimulationService simulation, ITelemetryService telemetry)
    {
        _simulation = simulation;
        _telemetry = telemetry;
    }

    /// <summary>Forces a high-priority alert on demand (body is optional).</summary>
    [HttpPost("critical-alert")]
    public async Task<ActionResult<IngestResultDto>> CriticalAlert([FromBody] CriticalAlertRequestDto? request)
    {
        try
        {
            return Accepted(await _simulation.TriggerCriticalAlertAsync(request ?? new CriticalAlertRequestDto()));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Pauses / resumes the queue worker so the backlog and priority ordering can be observed.</summary>
    [HttpPost("queue-pause")]
    public ActionResult<QueueStatusDto> PauseQueue([FromQuery] bool paused = true)
    {
        _telemetry.SetQueuePaused(paused);
        return Ok(_telemetry.GetQueueStatus());
    }

    /// <summary>Enqueues N normal readings on the standard queue (max 1000).</summary>
    [HttpPost("flood")]
    public async Task<ActionResult<QueueStatusDto>> Flood([FromQuery] int count = 50)
    {
        try
        {
            await _simulation.FloodStandardQueueAsync(count);
            return Accepted(_telemetry.GetQueueStatus());
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
