namespace UsersService.Models;

public class User
{
    public string Username { get; set; } = string.Empty;
    public int CompletedCount { get; set; }

    public List<PendingWorkItem> PendingItems { get; set; } = new();
}
