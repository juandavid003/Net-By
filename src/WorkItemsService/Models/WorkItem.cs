namespace WorkItemsService.Models;

public class WorkItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime DueDate { get; set; }
    public RelevanceLevel Relevance { get; set; }
    public WorkItemStatus Status { get; set; } = WorkItemStatus.Pendiente;
    public string? AssignedUsername { get; set; }
    public string? AssignmentReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
