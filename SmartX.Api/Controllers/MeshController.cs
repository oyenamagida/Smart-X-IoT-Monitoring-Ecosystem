using Microsoft.AspNetCore.Mvc;
using SmartX.Api.DTOs;
using SmartX.Api.Services;

namespace SmartX.Api.Controllers;

/// <summary>Network topology and mesh routing (Part 3). Thin: all graph/tree logic lives in <see cref="IMeshService"/> and the plain classes it uses.</summary>
[ApiController]
[Route("api/mesh")]
public class MeshController : ControllerBase
{
    private readonly IMeshService _service;

    public MeshController(IMeshService service)
    {
        _service = service;
    }

    /// <summary>All mesh nodes (with live status and coordinates) and edges (with weights).</summary>
    [HttpGet("topology")]
    public ActionResult<MeshTopologyDto> GetTopology() => Ok(_service.GetTopology());

    /// <summary>BFS from the gateway (or <paramref name="from"/>): connected / down / unreachable devices.</summary>
    [HttpGet("connected")]
    public ActionResult<MeshConnectedResultDto> GetConnected([FromQuery] string? from) => Ok(_service.GetConnected(from));

    /// <summary>Prim's MST over online nodes only, rooted at the gateway.</summary>
    [HttpGet("mst")]
    public ActionResult<MeshMstResultDto> GetMst() => Ok(_service.GetMst());

    /// <summary>Path to the gateway for one node: primary (MST) route, or a BFS alternative if the primary is unavailable.</summary>
    [HttpGet("nodes/{mac}/route")]
    public ActionResult<MeshRouteResultDto> GetRoute(string mac)
    {
        try
        {
            return Ok(_service.GetRoute(mac));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
    }

    /// <summary>Demo control: marks a node Down (also raises the Part 2 Disconnected alert for it).</summary>
    [HttpPost("nodes/{mac}/fail")]
    public async Task<ActionResult<MeshNodeActionResultDto>> FailNode(string mac)
    {
        try
        {
            return Ok(await _service.FailNodeAsync(mac));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
    }

    /// <summary>Demo control: brings a node back Online (also clears the Part 2 Disconnected alert for it).</summary>
    [HttpPost("nodes/{mac}/recover")]
    public async Task<ActionResult<MeshNodeActionResultDto>> RecoverNode(string mac)
    {
        try
        {
            return Ok(await _service.RecoverNodeAsync(mac));
        }
        catch (ArgumentException ex)
        {
            return NotFound(ex.Message);
        }
    }
}
