using WorkItemsService.Controllers;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

public interface IUsersApiClient
{
    Task<List<UserStatsDto>> GetUserStatsAsync(CancellationToken ct = default);
    Task NotifyAssignmentAsync(string username, WorkItem item, CancellationToken ct = default);
    Task NotifyCompletionAsync(string username, int workItemId, CancellationToken ct = default);
}
