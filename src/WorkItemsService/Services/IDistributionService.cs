using WorkItemsService.Models;

namespace WorkItemsService.Services;

public record AssignmentDecision(string Username, string Reason);

/// <summary>
/// Algoritmo de distribución de ítems de trabajo (reglas del caso de negocio).
/// </summary>
public interface IDistributionService
{
    Task<AssignmentDecision> DetermineAssigneeAsync(DateTime dueDate, RelevanceLevel relevance, CancellationToken ct = default);
}
