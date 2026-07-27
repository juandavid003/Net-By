using UsersService.Data;
using UsersService.Models;

namespace UsersService.Services;

public class UserService
{
    private readonly UsersDataStore _store;

    public UserService(UsersDataStore store)
    {
        _store = store;
    }

    public User Register(string username) => _store.GetOrAdd(username);

    public List<User> GetAll() => _store.GetAll().OrderBy(u => u.Username).ToList();

    public User? GetByUsername(string username) => _store.FindByUsername(username);

    public User AssignItem(string username, PendingWorkItem item)
    {
        var user = _store.FindByUsername(username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        user.PendingItems.Add(item);
        ResortPendingItems(user);
        return user;
    }

    public User CompleteItem(string username, int workItemId)
    {
        var user = _store.FindByUsername(username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        var item = user.PendingItems.FirstOrDefault(p => p.WorkItemId == workItemId)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no tiene pendiente el ítem {workItemId}.");

        user.PendingItems.Remove(item);
        user.CompletedCount++;
        ResortPendingItems(user);
        return user;
    }

    private static void ResortPendingItems(User user)
    {
        var ordered = user.PendingItems
            .OrderByDescending(p => p.Relevance)
            .ThenBy(p => p.DueDate)
            .ToList();

        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i;
        }
    }
}
