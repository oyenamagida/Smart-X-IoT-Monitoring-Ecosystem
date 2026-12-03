using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/queues")]
public class QueuesController : ControllerBase
{
    private readonly ITelemetryService _service;

    public QueuesController(ITelemetryService service)
    {
        _service = service;
    }

    [HttpGet("status")]
    public ActionResult<QueueStatusDto> GetStatus()
    {
        return Ok(_service.GetQueueStatus());
    }
}
