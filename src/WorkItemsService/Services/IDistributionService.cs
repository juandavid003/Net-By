using WorkItemsService.Models;

namespace WorkItemsService.Services;

public record AssignmentDecision(string Username, string Reason);

public interface IDistributionService
{
    Task<AssignmentDecision> DetermineAssigneeAsync(DateTime dueDate, RelevanceLevel relevance, CancellationToken ct = default);
}
