using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface ICommandApiClient
{
    Task<ApiResult<CommandResponseDto>> IssueAsync(CommandRequestDto request, CancellationToken ct = default);
    Task<ApiResult<CommandResponseDto>> UndoAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CommandResponseDto>> GetHistoryAsync(CancellationToken ct = default);
}
