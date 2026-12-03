using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface IActivityLog
{
    void Record(ActivityEvent evt);
    IReadOnlyList<ActivityEvent> GetAll();
}
