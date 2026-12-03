using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class InsightApiClient : IInsightApiClient
{
    private readonly HttpClient _http;

    public InsightApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<InsightsResponseDto> GetAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<InsightsResponseDto>("api/insights", SmartXJsonOptions.Default, ct);
        return result ?? new InsightsResponseDto();
    }
}
