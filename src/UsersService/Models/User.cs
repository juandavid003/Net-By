namespace UsersService.Models;

public class User
{
    public string Username { get; set; } = string.Empty;
    public int CompletedCount { get; set; }
    public List<PendingWorkItem> PendingItems { get; set; } = new();

    public int PendingCount => PendingItems.Count;
    public int HighRelevancePendingCount => PendingItems.Count(p => p.Relevance == RelevanceLevel.Alta);
    public bool IsSaturated => HighRelevancePendingCount > 3;
}
