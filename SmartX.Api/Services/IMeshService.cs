using SmartX.Api.DTOs;

namespace SmartX.Api.Services;

public interface IMeshService
{
    MeshTopologyDto GetTopology();

    /// <summary>BFS from <paramref name="startMac"/> (defaults to the gateway) over online nodes only.</summary>
    MeshConnectedResultDto GetConnected(string? startMac);

    /// <summary>Prim's MST over online nodes only, rooted at the gateway.</summary>
    MeshMstResultDto GetMst();

    /// <summary>Primary route along the current MST, or a BFS alternative that avoids down nodes if the primary is unavailable.</summary>
    MeshRouteResultDto GetRoute(string mac);

    Task<MeshNodeActionResultDto> FailNodeAsync(string mac);
    Task<MeshNodeActionResultDto> RecoverNodeAsync(string mac);
}
