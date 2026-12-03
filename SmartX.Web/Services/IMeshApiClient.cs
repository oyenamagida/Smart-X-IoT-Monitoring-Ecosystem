using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface IMeshApiClient
{
    Task<MeshTopologyDto> GetTopologyAsync(CancellationToken ct = default);
    Task<MeshConnectedResultDto> GetConnectedAsync(string? fromMac = null, CancellationToken ct = default);
    Task<MeshMstResultDto> GetMstAsync(CancellationToken ct = default);

    /// <summary>Null when the API does not know this MAC (404).</summary>
    Task<MeshRouteResultDto?> GetRouteAsync(string mac, CancellationToken ct = default);

    Task<MeshNodeActionResultDto?> FailNodeAsync(string mac, CancellationToken ct = default);
    Task<MeshNodeActionResultDto?> RecoverNodeAsync(string mac, CancellationToken ct = default);
}
