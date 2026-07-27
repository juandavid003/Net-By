using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.Dtos;
using UsersService.Models;

namespace UsersService.Services;

/// <summary>
/// Lógica de negocio de "Gestión de Usuarios": registro de usuarios de
/// referencia y seguimiento de su carga de ítems de trabajo (pendientes /
/// completados). La decisión de A QUIÉN asignar un nuevo ítem vive en el
/// microservicio de ítems de trabajo (DistributionService); aquí solo se
/// registra el resultado de esa decisión y se mantiene el estado del usuario.
/// </summary>
public class UserService : IUserService
{
    private readonly UsersDbContext _db;

    public UserService(UsersDbContext db)
    {
        _db = db;
    }

    public async Task<UserDetailDto> RegisterAsync(string username)
    {
        var existing = await _db.Users
            .Include(u => u.PendingItems)
            .FirstOrDefaultAsync(u => u.Username == username);

        if (existing is not null)
        {
            return ToDetailDto(existing);
        }

        var user = new User { Username = username };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return ToDetailDto(user);
    }

    public async Task<List<UserDetailDto>> GetAllAsync()
    {
        var users = await _db.Users
            .Include(u => u.PendingItems)
            .OrderBy(u => u.Username)
            .ToListAsync();

        return users.Select(ToDetailDto).ToList();
    }

    public async Task<UserDetailDto?> GetByUsernameAsync(string username)
    {
        var user = await _db.Users
            .Include(u => u.PendingItems)
            .FirstOrDefaultAsync(u => u.Username == username);

        return user is null ? null : ToDetailDto(user);
    }

    public async Task<List<UserStatsDto>> GetStatsAsync()
    {
        var users = await _db.Users
            .Include(u => u.PendingItems)
            .ToListAsync();

        return users.Select(u => new UserStatsDto(
            u.Username,
            PendingCount: u.PendingItems.Count,
            HighRelevancePendingCount: u.PendingItems.Count(p => p.Relevance == RelevanceLevel.Alta),
            CompletedCount: u.CompletedCount)
        ).ToList();
    }

    public async Task<UserDetailDto> AssignItemAsync(string username, AssignItemRequest request)
    {
        var user = await _db.Users
            .Include(u => u.PendingItems)
            .FirstOrDefaultAsync(u => u.Username == username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        user.PendingItems.Add(new PendingWorkItem
        {
            WorkItemId = request.WorkItemId,
            Title = request.Title,
            DueDate = request.DueDate,
            Relevance = request.Relevance
        });

        ResortPendingItems(user);

        await _db.SaveChangesAsync();
        return ToDetailDto(user);
    }

    public async Task<UserDetailDto> CompleteItemAsync(string username, int workItemId)
    {
        var user = await _db.Users
            .Include(u => u.PendingItems)
            .FirstOrDefaultAsync(u => u.Username == username)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no existe.");

        var item = user.PendingItems.FirstOrDefault(p => p.WorkItemId == workItemId)
            ?? throw new KeyNotFoundException($"El usuario '{username}' no tiene pendiente el ítem {workItemId}.");

        user.PendingItems.Remove(item);
        _db.PendingWorkItems.Remove(item);
        user.CompletedCount++;

        ResortPendingItems(user);

        await _db.SaveChangesAsync();
        return ToDetailDto(user);
    }

    /// <summary>
    /// Reordena la lista de pendientes de un usuario. Requisito del caso:
    /// "Ordenar la lista de pendientes por usuario después de cada asignación".
    /// Criterio de orden: primero alta relevancia, luego por fecha de entrega
    /// más próxima.
    /// </summary>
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
