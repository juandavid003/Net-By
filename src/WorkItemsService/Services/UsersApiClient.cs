using System.Net.Http.Json;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

public class UsersApiClient
{
    private readonly HttpClient _http;

    public UsersApiClient(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<UserInfo>> GetUsersAsync(CancellationToken ct = default)
    {
        var users = await _http.GetFromJsonAsync<List<UserInfo>>("api/users", ct);
        return users ?? new List<UserInfo>();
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
        var response = await _http.PostAsync($"api/users/{username}/complete/{workItemId}", new StringContent(string.Empty), ct);
        response.EnsureSuccessStatusCode();
    }
}
