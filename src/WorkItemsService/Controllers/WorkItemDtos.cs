using WorkItemsService.Services;

namespace WorkItemsService.Controllers;

public record CreateWorkItemRequest(string Title, string? Description, DateTime DueDate, RelevanceLevel Relevance);

public record WorkItemResponse(
    int Id,
    string Title,
    string? Description,
    DateTime DueDate,
    RelevanceLevel Relevance,
    WorkItemStatus Status,
    string? AssignedUsername,
    string? AssignmentReason,
    DateTime CreatedAt);

/// <summary>
/// Estadísticas de un usuario tal como las expone UsersService
/// (GET /api/users/stats). Es el contrato entre ambos microservicios.
/// </summary>
public record UserStatsDto(string Username, int PendingCount, int HighRelevancePendingCount, int CompletedCount)
{
    public bool IsSaturated => HighRelevancePendingCount > 3;
}
