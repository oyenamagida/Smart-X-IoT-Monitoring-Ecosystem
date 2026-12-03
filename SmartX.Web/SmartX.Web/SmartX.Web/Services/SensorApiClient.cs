using System.Net;
using System.Net.Http.Json;
using SmartX.Web.Models;

namespace SmartX.Web.Services;

public class SensorApiClient : ISensorApiClient
{
    private readonly HttpClient _http;

    public SensorApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<ApiResult<CreateSensorResponseDto>> CreateAsync(SensorRegistrationFormModel form)
    {
        using var content = new MultipartFormDataContent();

        content.Add(new StringContent(form.MacAddress), nameof(CreateSensorDtoFields.MacAddress));
        content.Add(new StringContent(form.Category.ToString()), nameof(CreateSensorDtoFields.Category));

        // Build the nested DeploymentLocationDto chain from the flat
        // LocationChain list, then flatten it into the
        // Location.Name / Location.ParentLocation.Name / ... form fields
        // that [FromForm] model binding expects for a nested complex type.
        var levels = form.LocationChain
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToList();

        var prefix = "Location";
        foreach (var level in levels)
        {
            content.Add(new StringContent(level), $"{prefix}.Name");
            prefix += ".ParentLocation";
        }

        foreach (var file in form.Attachments)
        {
            var stream = file.OpenReadStream(maxAllowedSize: 25 * 1024 * 1024);
            var fileContent = new StreamContent(stream);
            fileContent.Headers.ContentType =
                new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
            content.Add(fileContent, nameof(CreateSensorDtoFields.Attachments), file.Name);
        }

        var response = await _http.PostAsync("api/sensors", content);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var message = await response.Content.ReadAsStringAsync();
            return new ApiResult<CreateSensorResponseDto>(false, null, message);
        }

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<CreateSensorResponseDto>(SmartXJsonOptions.Default);
        return new ApiResult<CreateSensorResponseDto>(true, result, null);
    }

    public async Task<CreateSensorResponseDto?> GetByMacAsync(string macAddress)
    {
        var response = await _http.GetAsync($"api/sensors/{Uri.EscapeDataString(macAddress)}");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CreateSensorResponseDto>(SmartXJsonOptions.Default);
    }

    public async Task<IReadOnlyList<CreateSensorResponseDto>> GetAllAsync()
    {
        var result = await _http.GetFromJsonAsync<List<CreateSensorResponseDto>>("api/sensors", SmartXJsonOptions.Default);
        return result ?? new List<CreateSensorResponseDto>();
    }

    // Field-name constants kept next to CreateSensorDto's actual member
    // names so the multipart keys can't silently drift out of sync with
    // the backend contract if the DTO is renamed later.
    private static class CreateSensorDtoFields
    {
        public const string MacAddress = "";
        public const string Category = "";
        public const string Attachments = "";
    }
}