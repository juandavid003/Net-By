namespace WorkItemsService.Models;

public class UserInfo
{
    public string Username { get; set; } = string.Empty;
    public int PendingCount { get; set; }
    public int HighRelevancePendingCount { get; set; }
    public int CompletedCount { get; set; }

    public bool IsSaturated => HighRelevancePendingCount > 3;
}
