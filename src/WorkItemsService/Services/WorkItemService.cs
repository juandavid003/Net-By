using Microsoft.EntityFrameworkCore;
using WorkItemsService.Data;
using WorkItemsService.Dtos;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

/// <summary>
/// Lógica de negocio de "Gestión de Ítems de Trabajo": alta de ítems,
/// disparo del algoritmo de distribución al crearlos y marcado de
/// completados, propagando cada cambio de estado a UsersService.
/// </summary>
public class WorkItemService : IWorkItemService
{
    private readonly WorkItemsDbContext _db;
    private readonly IDistributionService _distributionService;
    private readonly IUsersApiClient _usersApiClient;
    private readonly ILogger<WorkItemService> _logger;

    public WorkItemService(
        WorkItemsDbContext db,
        IDistributionService distributionService,
        IUsersApiClient usersApiClient,
        ILogger<WorkItemService> logger)
    {
        _db = db;
        _distributionService = distributionService;
        _usersApiClient = usersApiClient;
        _logger = logger;
    }

    public async Task<WorkItemResponse> CreateAsync(CreateWorkItemRequest request, CancellationToken ct = default)
    {
        var item = new WorkItem
        {
            Title = request.Title,
            Description = request.Description,
            DueDate = request.DueDate,
            Relevance = request.Relevance,
            Status = WorkItemStatus.Pendiente
        };

        _db.WorkItems.Add(item);
        await _db.SaveChangesAsync(ct);

        try
        {
            var decision = await _distributionService.DetermineAssigneeAsync(item.DueDate, item.Relevance, ct);
            item.AssignedUsername = decision.Username;
            item.AssignmentReason = decision.Reason;
            await _db.SaveChangesAsync(ct);

            await _usersApiClient.NotifyAssignmentAsync(decision.Username, item, ct);
        }
        catch (InvalidOperationException ex)
        {
            // No hay usuarios elegibles todavía: el ítem queda pendiente sin
            // asignar en lugar de fallar la creación completa.
            item.AssignmentReason = $"Sin asignar: {ex.Message}";
            await _db.SaveChangesAsync(ct);
            _logger.LogWarning(ex, "No se pudo asignar el ítem {ItemId} al crearlo", item.Id);
        }

        return ToResponse(item);
    }

    public async Task<List<WorkItemResponse>> GetAllAsync()
        => await _db.WorkItems.OrderByDescending(w => w.CreatedAt).Select(w => ToResponse(w)).ToListAsync();

    public async Task<WorkItemResponse?> GetByIdAsync(int id)
    {
        var item = await _db.WorkItems.FindAsync(id);
        return item is null ? null : ToResponse(item);
    }

    public async Task<List<WorkItemResponse>> GetByUsernameAsync(string username)
        => await _db.WorkItems
            .Where(w => w.AssignedUsername == username)
            .OrderByDescending(w => w.CreatedAt)
            .Select(w => ToResponse(w))
            .ToListAsync();

    public async Task<WorkItemResponse> CompleteAsync(int id, CancellationToken ct = default)
    {
        var item = await _db.WorkItems.FindAsync(new object?[] { id }, ct)
            ?? throw new KeyNotFoundException($"El ítem {id} no existe.");

        if (item.Status == WorkItemStatus.Completado)
        {
            throw new InvalidOperationException($"El ítem {id} ya estaba completado.");
        }

        item.Status = WorkItemStatus.Completado;
        await _db.SaveChangesAsync(ct);

        if (!string.IsNullOrEmpty(item.AssignedUsername))
        {
            await _usersApiClient.NotifyCompletionAsync(item.AssignedUsername, item.Id, ct);
        }

        return ToResponse(item);
    }

    private static WorkItemResponse ToResponse(WorkItem item) => new(
        item.Id,
        item.Title,
        item.Description,
        item.DueDate,
        item.Relevance,
        item.Status,
        item.AssignedUsername,
        item.AssignmentReason,
        item.CreatedAt);
}
