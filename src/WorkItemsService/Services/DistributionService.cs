using WorkItemsService.Models;

namespace WorkItemsService.Services;

public class DistributionService
{
    private const int DaysConsideredNearDue = 3;

    private readonly UsersApiClient _usersApiClient;

    public DistributionService(UsersApiClient usersApiClient)
    {
        _usersApiClient = usersApiClient;
    }

    public async Task<(string Username, string Reason)> DetermineAssigneeAsync(DateTime dueDate, RelevanceLevel relevance, CancellationToken ct = default)
    {
        var allUsers = await _usersApiClient.GetUsersAsync(ct);
        if (allUsers.Count == 0)
        {
            throw new InvalidOperationException("No hay usuarios registrados para la distribución de ítems.");
        }

        var eligible = allUsers.Where(u => !u.IsSaturated).ToList();

        var saturationBypassed = false;
        if (eligible.Count == 0)
        {
            eligible = allUsers;
            saturationBypassed = true;
        }

        var isNearDue = (dueDate.Date - DateTime.UtcNow.Date).TotalDays < DaysConsideredNearDue;

        var chosen = eligible
            .OrderBy(u => u.PendingCount)
            .ThenBy(u => u.Username, StringComparer.Ordinal)
            .First();

        var prefix = saturationBypassed
            ? "Todos los usuarios estaban saturados (>3 ítems de alta relevancia); se ignoró la regla de saturación. "
            : string.Empty;

        var rule = isNearDue
            ? $"Vencimiento próximo (< {DaysConsideredNearDue} días): asignado a '{chosen.Username}' por tener menos ítems pendientes ({chosen.PendingCount}), sin considerar la relevancia."
            : $"Relevancia {relevance} sin vencimiento próximo: asignado a '{chosen.Username}' por ser el usuario elegible con menos ítems pendientes ({chosen.PendingCount}).";

        return (chosen.Username, prefix + rule);
    }
}
