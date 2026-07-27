using UsersService.Controllers;
using UsersService.Data;
using UsersService.Models;

namespace UsersService.Services;

public class UserService : IUserService
{
    private readonly UsersDataStore _store;

    public UserService(UsersDataStore store)
    {
        _store = store;
    }

    public Task<UserDetailDto> RegisterAsync(string username)
        => Task.FromResult(ToDetailDto(_store.GetOrAdd(username)));

    public Task<List<UserDetailDto>> GetAllAsync()
        => Task.FromResult(_store.GetAll().OrderBy(u => u.Username).Select(ToDetailDto).ToList());

    public Task<UserDetailDto?> GetByUsernameAsync(string username)
    {
        var user = _store.FindByUsername(username);
        return Task.FromResult(user is null ? null : ToDetailDto(user));
    }

    public Task<List<UserStatsDto>> GetStatsAsync()
    {
        var stats = _store.GetAll().Select(u => new UserStatsDto(
            u.Username,
            PendingCount: u.PendingItems.Count,
            HighRelevancePendingCount: u.PendingItems.Count(p => p.Relevance == RelevanceLevel.Alta),
            CompletedCount: u.CompletedCount)
        ).ToList();

        return Task.FromResult(stats);
    }

    public Task<UserDetailDto> AssignItemAsync(string username, AssignItemRequest request)
    {
        var user = _store.FindByUsername(username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        user.PendingItems.Add(new PendingWorkItem
        {
            WorkItemId = request.WorkItemId,
            Title = request.Title,
            DueDate = request.DueDate,
            Relevance = request.Relevance
        });

        ResortPendingItems(user);
        return Task.FromResult(ToDetailDto(user));
    }

    public Task<UserDetailDto> CompleteItemAsync(string username, int workItemId)
    {
        var user = _store.FindByUsername(username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        var item = user.PendingItems.FirstOrDefault(p => p.WorkItemId == workItemId)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no tiene pendiente el ítem {workItemId}.");

        user.PendingItems.Remove(item);
        user.CompletedCount++;

        ResortPendingItems(user);
        return Task.FromResult(ToDetailDto(user));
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

    private static UserDetailDto ToDetailDto(User user)
    {
        var pending = user.PendingItems
            .OrderBy(p => p.SortOrder)
            .Select(p => new PendingItemDto(p.WorkItemId, p.Title, p.DueDate, p.Relevance, p.SortOrder))
            .ToList();

        return new UserDetailDto(user.Username, user.CompletedCount, pending.Count, pending);
    }
}
