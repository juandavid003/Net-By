using UsersService.Models;

namespace UsersService.Controllers;

public record Register(string Username);

public record AssignItemRequest(int WorkItemId, string Title, DateTime DueDate, RelevanceLevel Relevance);

public record CompleteItemRequest(int WorkItemId);

public record PendingItemDto(int WorkItemId, string Title, DateTime DueDate, RelevanceLevel Relevance, int SortOrder);

public record UserDetailDto(string Username, int CompletedCount, int PendingCount, List<PendingItemDto> PendingItems);

public record UserStatsDto(string Username, int PendingCount, int HighRelevancePendingCount, int CompletedCount)
{
    public bool IsSaturated => HighRelevancePendingCount > 3;
}
