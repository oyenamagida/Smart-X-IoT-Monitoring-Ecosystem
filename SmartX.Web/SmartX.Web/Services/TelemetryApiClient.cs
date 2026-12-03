using System.Net;
using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class TelemetryApiClient : ITelemetryApiClient
{
    private readonly HttpClient _http;

    public TelemetryApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ApiResult<IngestResultDto>> IngestAsync(TelemetryReadingDto dto)
    {
        var response = await _http.PostAsJsonAsync("api/telemetry", dto, SmartXJsonOptions.Default);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var message = await response.Content.ReadAsStringAsync();
            return new ApiResult<IngestResultDto>(false, null, message);
        }

        response.EnsureSuccessStatusCode();
        // Part 2: the API queues the packet and answers 202 with an IngestResultDto (not the stored reading).
        var result = await response.Content.ReadFromJsonAsync<IngestResultDto>(SmartXJsonOptions.Default);
        return new ApiResult<IngestResultDto>(true, result, null);
    }

    public async Task<PowerComparisonResult?> GetDetailedComparisonAsync(Guid sensor1, Guid sensor2)
    {
        var response = await _http.GetAsync(
            $"api/telemetry/compare/detailed?sensor1={sensor1}&sensor2={sensor2}");

        if (response.StatusCode == HttpStatusCode.BadRequest)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<PowerComparisonResult>(SmartXJsonOptions.Default);
    }

    public async Task<IReadOnlyList<SensorReading>> GetHistoryAsync(Guid sensorId)
    {
        var result = await _http.GetFromJsonAsync<List<SensorReading>>(
            $"api/telemetry/{sensorId}", SmartXJsonOptions.Default);
        return result ?? new List<SensorReading>();
    }

    public async Task<IReadOnlyList<SensorReading>?> GetTimelineAsync(Guid sensorId, DateTime? fromUtc = null,
        DateTime? toUtc = null, string? metric = null, CancellationToken ct = default)
    {
        var parts = new List<string>();
        if (fromUtc is not null)
            parts.Add($"from={Uri.EscapeDataString(DateTime.SpecifyKind(fromUtc.Value, DateTimeKind.Utc).ToString("o"))}");
        if (toUtc is not null)
            parts.Add($"to={Uri.EscapeDataString(DateTime.SpecifyKind(toUtc.Value, DateTimeKind.Utc).ToString("o"))}");
        if (!string.IsNullOrWhiteSpace(metric))
            parts.Add($"metric={Uri.EscapeDataString(metric)}");

        var url = $"api/telemetry/{sensorId}/timeline" + (parts.Count > 0 ? "?" + string.Join("&", parts) : "");

        using var response = await _http.GetAsync(url, ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<SensorReading>>(SmartXJsonOptions.Default, ct)
               ?? new List<SensorReading>();
    }

    public async Task<QueueStatusDto> GetQueueStatusAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<QueueStatusDto>("api/queues/status", SmartXJsonOptions.Default, ct);
        return result ?? new QueueStatusDto();
    }

    public async Task<TelemetryLogPageDto?> GetLogAsync(Guid sensorId, DateTime? fromUtc, DateTime? toUtc,
        string? metric, int page, int pageSize, CancellationToken ct = default)
    {
        var parts = new List<string> { $"page={page}", $"pageSize={pageSize}" };
        if (fromUtc is not null)
            parts.Add($"from={Uri.EscapeDataString(DateTime.SpecifyKind(fromUtc.Value, DateTimeKind.Utc).ToString("o"))}");
        if (toUtc is not null)
            parts.Add($"to={Uri.EscapeDataString(DateTime.SpecifyKind(toUtc.Value, DateTimeKind.Utc).ToString("o"))}");
        if (!string.IsNullOrWhiteSpace(metric))
            parts.Add($"metric={Uri.EscapeDataString(metric)}");

        using var response = await _http.GetAsync($"api/telemetry/{sensorId}/log?" + string.Join("&", parts), ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TelemetryLogPageDto>(SmartXJsonOptions.Default, ct);
    }

    public async Task<TelemetryBenchmarkResultDto?> GetBenchmarkAsync(Guid sensorId, DateTime fromUtc, DateTime toUtc,
        string? metric, CancellationToken ct = default)
    {
        var parts = new List<string>
        {
            $"from={Uri.EscapeDataString(DateTime.SpecifyKind(fromUtc, DateTimeKind.Utc).ToString("o"))}",
            $"to={Uri.EscapeDataString(DateTime.SpecifyKind(toUtc, DateTimeKind.Utc).ToString("o"))}"
        };
        if (!string.IsNullOrWhiteSpace(metric))
            parts.Add($"metric={Uri.EscapeDataString(metric)}");

        using var response = await _http.GetAsync($"api/telemetry/{sensorId}/benchmark?" + string.Join("&", parts), ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TelemetryBenchmarkResultDto>(SmartXJsonOptions.Default, ct);
    }
}
