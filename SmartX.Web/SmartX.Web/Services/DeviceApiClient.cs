using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class DeviceApiClient : IDeviceApiClient
{
    private readonly HttpClient _http;

    public DeviceApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<DeviceStateDto>> SearchAsync(DeviceQuery query, CancellationToken ct = default)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(query.Search))
            parts.Add($"search={Uri.EscapeDataString(query.Search.Trim())}");
        if (query.Category is not null)
            parts.Add($"category={query.Category}");
        if (query.AlertState is not null)
            parts.Add($"alertState={query.AlertState}");

        var url = parts.Count == 0 ? "api/devices" : "api/devices?" + string.Join("&", parts);

        var result = await _http.GetFromJsonAsync<List<DeviceStateDto>>(url, SmartXJsonOptions.Default, ct);
        return result ?? new List<DeviceStateDto>();
    }

    public async Task<ActiveAlertsResponseDto> GetActiveAlertsAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<ActiveAlertsResponseDto>("api/alerts/active", SmartXJsonOptions.Default, ct);
        return result ?? new ActiveAlertsResponseDto();
    }
}
