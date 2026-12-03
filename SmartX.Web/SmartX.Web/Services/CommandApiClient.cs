using System.Net;
using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class CommandApiClient : ICommandApiClient
{
    private readonly HttpClient _http;

    public CommandApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ApiResult<CommandResponseDto>> IssueAsync(CommandRequestDto request, CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.PostAsJsonAsync("api/commands", request, SmartXJsonOptions.Default, ct);
            return await ToResultAsync(response, ct);
        }
        catch (HttpRequestException ex)
        {
            return new ApiResult<CommandResponseDto>(false, null, $"Could not reach the API: {ex.Message}");
        }
    }

    public async Task<ApiResult<CommandResponseDto>> UndoAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await _http.PostAsync("api/commands/undo", null, ct);
            return await ToResultAsync(response, ct);
        }
        catch (HttpRequestException ex)
        {
            return new ApiResult<CommandResponseDto>(false, null, $"Could not reach the API: {ex.Message}");
        }
    }

    public async Task<IReadOnlyList<CommandResponseDto>> GetHistoryAsync(CancellationToken ct = default)
    {
        var result = await _http.GetFromJsonAsync<List<CommandResponseDto>>("api/commands/history", SmartXJsonOptions.Default, ct);
        return result ?? new List<CommandResponseDto>();
    }

    // 400 (bad input), 404 and 409 (nothing to undo) carry a plain-text message the UI shows as-is.
    private static async Task<ApiResult<CommandResponseDto>> ToResultAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
        {
            var value = await response.Content.ReadFromJsonAsync<CommandResponseDto>(SmartXJsonOptions.Default, ct);
            return new ApiResult<CommandResponseDto>(true, value, null);
        }

        var body = (await response.Content.ReadAsStringAsync(ct)).Trim().Trim('"');
        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => string.IsNullOrEmpty(body) ? "The API rejected the command." : body,
            HttpStatusCode.NotFound => string.IsNullOrEmpty(body) ? "The device was not found." : body,
            HttpStatusCode.Conflict => string.IsNullOrEmpty(body) ? "There is nothing to undo." : body,
            _ => $"Unexpected API response ({(int)response.StatusCode})."
        };
        return new ApiResult<CommandResponseDto>(false, null, message);
    }
}
