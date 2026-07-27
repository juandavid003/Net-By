namespace WorkItemsService.Services;

public class WorkItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public RelevanceLevel Relevance { get; set; }
    public WorkItemStatus Status { get; set; } = WorkItemStatus.Pendiente;

    /// <summary>Username del usuario asignado por el algoritmo de distribución.</summary>
    public string? AssignedUsername { get; set; }

    /// <summary>Explicación de qué regla del algoritmo determinó la asignación (trazabilidad).</summary>
    public string? AssignmentReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
