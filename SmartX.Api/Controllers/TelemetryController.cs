using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Models;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/telemetry")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryService _service;

    public TelemetryController(ITelemetryService service)
    {
        _service = service;
    }

    /// <summary>Accepts a packet for processing (202). It is queued, not yet stored.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(IngestResultDto), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<IngestResultDto>> Ingest([FromBody] TelemetryReadingDto dto)
    {
        try
        {
            var result = await _service.IngestAsync(dto);

            return Accepted(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("compare/detailed")]
public async Task<ActionResult<PowerComparisonResult>> GetLoadComparisonAsync(Guid sensor1, Guid sensor2)
{
    try
    {
        var result = await _service.GetLoadComparisonAsync(sensor1, sensor2);
        return Ok(result);
    }
    catch (ArgumentException ex)
    {
        return BadRequest(ex.Message);
    }
}

    [HttpGet("{sensorId:guid}")]
    public async Task<ActionResult<IReadOnlyList<SensorReading>>> GetHistory(Guid sensorId)
    {
        var readings = await _service.GetHistoryAsync(sensorId);
        return Ok(readings);
    }

    /// <summary>Timestamp-ordered history (SortedDictionary). Optional from/to (ISO 8601) and metric filters.</summary>
    [HttpGet("{sensorId:guid}/timeline")]
    public async Task<ActionResult<IReadOnlyList<SensorReading>>> GetTimeline(
        Guid sensorId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? metric)
    {
        var readings = await _service.GetTimelineAsync(sensorId, from, to, metric);

        if (readings == null)
            return NotFound();

        return Ok(readings);
    }

    /// <summary>AVL tree range query (Part 3): all readings for this sensor between from and to, optionally filtered to one metric.</summary>
    [HttpGet("{sensorId:guid}/range")]
    public async Task<ActionResult<TelemetryRangeResultDto>> GetRange(
        Guid sensorId, [FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] string? metric)
    {
        var result = await _service.GetRangeAsync(sensorId, from, to, metric);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>Paged historical log (Part 3), newest first, for the topology page's history panel.</summary>
    [HttpGet("{sensorId:guid}/log")]
    public async Task<ActionResult<TelemetryLogPageDto>> GetLog(
        Guid sensorId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] string? metric,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var result = await _service.GetLogAsync(sensorId, from, to, metric, page, pageSize);
        return result == null ? NotFound() : Ok(result);
    }

    /// <summary>AVL tree range query vs. a linear scan of the equivalent list, same inputs, both timed (Part 3).</summary>
    [HttpGet("{sensorId:guid}/benchmark")]
    public async Task<ActionResult<TelemetryBenchmarkResultDto>> GetBenchmark(
        Guid sensorId, [FromQuery] DateTime from, [FromQuery] DateTime to, [FromQuery] string? metric)
    {
        var result = await _service.GetBenchmarkAsync(sensorId, from, to, metric);
        return result == null ? NotFound() : Ok(result);
    }
}
