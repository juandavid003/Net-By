using WorkItemsService.Dtos;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

/// <summary>
/// Cliente HTTP hacia el microservicio de Gestión de Usuarios. Es el único
/// punto por donde WorkItemsService se comunica con el otro microservicio,
/// manteniendo la separación de responsabilidades entre ambos.
/// </summary>
public interface IUsersApiClient
{
    Task<List<UserStatsDto>> GetUserStatsAsync(CancellationToken ct = default);
    Task NotifyAssignmentAsync(string username, WorkItem item, CancellationToken ct = default);
    Task NotifyCompletionAsync(string username, int workItemId, CancellationToken ct = default);
}
