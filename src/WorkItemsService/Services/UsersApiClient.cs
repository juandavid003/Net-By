using System.Net.Http.Json;
using WorkItemsService.Controllers;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

public class UsersApiClient : IUsersApiClient
{
    private readonly HttpClient _http;

    public UsersApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<UserStatsDto>> GetUserStatsAsync(CancellationToken ct = default)
    {
        var stats = await _http.GetFromJsonAsync<List<UserStatsDto>>("api/users/stats", ct);
        return stats ?? new List<UserStatsDto>();
    }

    public async Task NotifyAssignmentAsync(string username, WorkItem item, CancellationToken ct = default)
    {
        var body = new
        {
            WorkItemId = item.Id,
            item.Title,
            item.DueDate,
            Relevance = item.Relevance.ToString()
        };

        var response = await _http.PostAsJsonAsync($"api/users/{username}/assign", body, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task NotifyCompletionAsync(string username, int workItemId, CancellationToken ct = default)
    {
        var body = new { WorkItemId = workItemId };
        var response = await _http.PostAsJsonAsync($"api/users/{username}/complete", body, ct);
        response.EnsureSuccessStatusCode();
    }
}
