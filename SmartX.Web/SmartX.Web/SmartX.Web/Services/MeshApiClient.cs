using System.Net;
using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class MeshApiClient : IMeshApiClient
{
    private readonly HttpClient _http;

    public MeshApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<MeshTopologyDto> GetTopologyAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<MeshTopologyDto>("api/mesh/topology", SmartXJsonOptions.Default, ct);
        return result ?? new MeshTopologyDto();
    }

    public async Task<MeshConnectedResultDto> GetConnectedAsync(string? fromMac = null, CancellationToken ct = default)
    {
        var url = "api/mesh/connected" + (string.IsNullOrWhiteSpace(fromMac) ? "" : $"?from={Uri.EscapeDataString(fromMac)}");
        var result = await _http.GetFromJsonAsync<MeshConnectedResultDto>(url, SmartXJsonOptions.Default, ct);
        return result ?? new MeshConnectedResultDto();
    }

    public async Task<MeshMstResultDto> GetMstAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<MeshMstResultDto>("api/mesh/mst", SmartXJsonOptions.Default, ct);
        return result ?? new MeshMstResultDto();
    }

    public async Task<MeshRouteResultDto?> GetRouteAsync(string mac, CancellationToken ct = default)
    {
        var response = await _http.GetAsync($"api/mesh/nodes/{Uri.EscapeDataString(mac)}/route", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MeshRouteResultDto>(SmartXJsonOptions.Default, ct);
    }

    public async Task<MeshNodeActionResultDto?> FailNodeAsync(string mac, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"api/mesh/nodes/{Uri.EscapeDataString(mac)}/fail", null, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MeshNodeActionResultDto>(SmartXJsonOptions.Default, ct);
    }

    public async Task<MeshNodeActionResultDto?> RecoverNodeAsync(string mac, CancellationToken ct = default)
    {
        var response = await _http.PostAsync($"api/mesh/nodes/{Uri.EscapeDataString(mac)}/recover", null, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MeshNodeActionResultDto>(SmartXJsonOptions.Default, ct);
    }
}
