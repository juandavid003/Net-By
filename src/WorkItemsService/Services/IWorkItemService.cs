using WorkItemsService.Controllers;

namespace WorkItemsService.Services;

public interface IWorkItemService
{
    Task<WorkItemResponse> CreateAsync(CreateWorkItemRequest request, CancellationToken ct = default);
    Task<List<WorkItemResponse>> GetAllAsync();
    Task<WorkItemResponse?> GetByIdAsync(int id);
    Task<List<WorkItemResponse>> GetByUsernameAsync(string username);
    Task<WorkItemResponse> CompleteAsync(int id, CancellationToken ct = default);
}
