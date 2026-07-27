using WorkItemsService.Data;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

public class WorkItemService
{
    private readonly WorkItemsDataStore _store;
    private readonly DistributionService _distributionService;
    private readonly UsersApiClient _usersApiClient;
    private readonly ILogger<WorkItemService> _logger;

    public WorkItemService(
        WorkItemsDataStore store,
        DistributionService distributionService,
        UsersApiClient usersApiClient,
        ILogger<WorkItemService> logger)
    {
        _store = store;
        _distributionService = distributionService;
        _usersApiClient = usersApiClient;
        _logger = logger;
    }

    public async Task<WorkItem> CreateAsync(WorkItem item, CancellationToken ct = default)
    {
        item.Status = WorkItemStatus.Pendiente;
        item.AssignedUsername = null;
        item.AssignmentReason = null;
        item.CreatedAt = DateTime.UtcNow;

        _store.Add(item);

        try
        {
            var (username, reason) = await _distributionService.DetermineAssigneeAsync(item.DueDate, item.Relevance, ct);
            item.AssignedUsername = username;
            item.AssignmentReason = reason;

            await _usersApiClient.NotifyAssignmentAsync(username, item, ct);
        }
        catch (InvalidOperationException ex)
        {
            item.AssignmentReason = $"Sin asignar: {ex.Message}";
            _logger.LogWarning(ex, "No se pudo asignar el ítem {ItemId} al crearlo", item.Id);
        }

        return item;
    }

    public List<WorkItem> GetAll() => _store.GetAll().OrderByDescending(w => w.CreatedAt).ToList();

    public WorkItem? GetById(int id) => _store.FindById(id);

    public List<WorkItem> GetByUsername(string username)
        => _store.GetByUsername(username).OrderByDescending(w => w.CreatedAt).ToList();

    public async Task<WorkItem> CompleteAsync(int id, CancellationToken ct = default)
    {
        var item = _store.FindById(id)
            ?? throw new KeyNotFoundException($"El ítem {id} no existe.");

        if (item.Status == WorkItemStatus.Completado)
        {
            throw new InvalidOperationException($"El ítem {id} ya estaba completado.");
        }

        item.Status = WorkItemStatus.Completado;

        if (!string.IsNullOrEmpty(item.AssignedUsername))
        {
            await _usersApiClient.NotifyCompletionAsync(item.AssignedUsername, item.Id, ct);
        }

        return item;
    }
}
