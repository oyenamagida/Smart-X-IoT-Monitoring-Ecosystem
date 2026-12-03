using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

[ApiController]
[Route("api/commands")]
public class CommandsController : ControllerBase
{
    private readonly ICommandService _service;

    public CommandsController(ICommandService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<ActionResult<CommandResponseDto>> Issue([FromBody] CommandRequestDto request)
    {
        try
        {
            return Ok(await _service.IssueAsync(request));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Pops the most recent command and restores the previous state. 409 when there is nothing to undo.</summary>
    [HttpPost("undo")]
    public async Task<ActionResult<CommandResponseDto>> Undo()
    {
        try
        {
            return Ok(await _service.UndoAsync());
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(ex.Message);
        }
    }

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<CommandResponseDto>>> GetHistory()
    {
        return Ok(await _service.GetHistoryAsync());
    }
}
