using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface IInsightApiClient
{
    Task<InsightsResponseDto> GetAsync(CancellationToken ct = default);
}
