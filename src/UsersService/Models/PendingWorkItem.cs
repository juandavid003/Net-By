namespace UsersService.Models;

public class PendingWorkItem
{
    public int WorkItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public RelevanceLevel Relevance { get; set; }
    public int SortOrder { get; set; }
}
