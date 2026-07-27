using UsersService.Models;

namespace UsersService.Dtos;

/// <summary>Petición para registrar la referencia de un usuario existente en otro sistema.</summary>
public record RegisterUserRequest(string Username);

/// <summary>
/// Notificación enviada por WorkItemsService cuando el algoritmo de
/// distribución asignó un ítem a este usuario.
/// </summary>
public record AssignItemRequest(int WorkItemId, string Title, DateTime DueDate, RelevanceLevel Relevance);

/// <summary>Notificación enviada por WorkItemsService cuando un ítem del usuario se completó.</summary>
public record CompleteItemRequest(int WorkItemId);

/// <summary>Resumen de un ítem pendiente, ya ordenado, dentro de la lista de un usuario.</summary>
public record PendingItemDto(int WorkItemId, string Title, DateTime DueDate, RelevanceLevel Relevance, int SortOrder);

/// <summary>Detalle completo de un usuario: contadores y lista de pendientes ordenada.</summary>
public record UserDetailDto(string Username, int CompletedCount, int PendingCount, List<PendingItemDto> PendingItems);

/// <summary>
/// Estadísticas mínimas que necesita el algoritmo de distribución de
/// WorkItemsService para decidir a quién asignar un nuevo ítem.
/// </summary>
public record UserStatsDto(string Username, int PendingCount, int HighRelevancePendingCount, int CompletedCount)
{
    /// <summary>Saturado: más de 3 ítems de alta relevancia pendientes.</summary>
    public bool IsSaturated => HighRelevancePendingCount > 3;
}
