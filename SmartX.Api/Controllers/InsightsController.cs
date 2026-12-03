using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/insights")]
public class InsightsController : ControllerBase
{
    private readonly IInsightService _service;

    public InsightsController(IInsightService service)
    {
        _service = service;
    }

    /// <summary>Suggested actions (pattern based) and automated insights (problem devices).</summary>
    [HttpGet]
    public ActionResult<InsightsResponseDto> Get()
    {
        return Ok(_service.GetInsights());
    }
}
