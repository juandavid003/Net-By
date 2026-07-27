using WorkItemsService.Dtos;
using WorkItemsService.Models;

namespace WorkItemsService.Services;

/// <summary>
/// Implementa el algoritmo de distribución descrito en el caso de negocio:
///
///  1) Saturación: un usuario con más de 3 ítems de ALTA relevancia
///     pendientes queda excluido de la distribución.
///  2) Vencimiento próximo (menos de 3 días desde hoy): se asigna al
///     usuario elegible con menos ítems de trabajo pendientes,
///     sin importar la relevancia del ítem.
///  3) Sin vencimiento próximo: los ítems relevantes tienen prioridad de
///     asignación, pero el desempate sigue siendo el mismo, el usuario
///     elegible con menor lista de pendientes. Por eso, a nivel de una
///     asignación individual, las reglas (2) y (3) convergen al mismo
///     criterio de selección una vez descartados los usuarios saturados.
///
/// Después de decidir, quien llama a este servicio es responsable de
/// notificar a UsersService (dueño del estado del usuario) y de que ese
/// microservicio reordene la lista de pendientes del usuario asignado.
/// </summary>
public class DistributionService : IDistributionService
{
    private const int DaysConsideredNearDue = 3;
    private const int SaturationThreshold = 3;

    private readonly IUsersApiClient _usersApiClient;

    public DistributionService(IUsersApiClient usersApiClient)
    {
        _usersApiClient = usersApiClient;
    }

    public async Task<AssignmentDecision> DetermineAssigneeAsync(DateTime dueDate, RelevanceLevel relevance, CancellationToken ct = default)
    {
        var allUsers = await _usersApiClient.GetUserStatsAsync(ct);
        if (allUsers.Count == 0)
        {
            throw new InvalidOperationException("No hay usuarios registrados para la distribución de ítems.");
        }

        var eligible = allUsers.Where(u => !u.IsSaturated).ToList();

        var saturationBypassed = false;
        if (eligible.Count == 0)
        {
            // Caso límite no cubierto explícitamente por el enunciado: si TODOS
            // los usuarios están saturados no hay a quién asignar. Para no
            // bloquear la operación, se ignora la regla de saturación como
            // último recurso y se deja constancia en el motivo de asignación.
            eligible = allUsers;
            saturationBypassed = true;
        }

        var isNearDue = (dueDate.Date - DateTime.UtcNow.Date).TotalDays < DaysConsideredNearDue;

        var chosen = eligible
            .OrderBy(u => u.PendingCount)
            .ThenBy(u => u.Username, StringComparer.Ordinal)
            .First();

        var reason = BuildReason(isNearDue, relevance, saturationBypassed, chosen);
        return new AssignmentDecision(chosen.Username, reason);
    }

    private static string BuildReason(bool isNearDue, RelevanceLevel relevance, bool saturationBypassed, UserStatsDto chosen)
    {
        var prefix = saturationBypassed
            ? "Todos los usuarios estaban saturados (>3 ítems de alta relevancia); se ignoró la regla de saturación. "
            : string.Empty;

        var rule = isNearDue
            ? $"Vencimiento próximo (< {DaysConsideredNearDue} días): asignado a '{chosen.Username}' por tener menos ítems pendientes ({chosen.PendingCount}), sin considerar la relevancia."
            : $"Relevancia {relevance} sin vencimiento próximo: asignado a '{chosen.Username}' por ser el usuario elegible con menos ítems pendientes ({chosen.PendingCount}).";

        return prefix + rule;
    }
}
