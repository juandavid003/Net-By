namespace UsersService.Services;

/// <summary>
/// Copia de control de un ítem de trabajo pendiente asignado a un usuario.
/// El dueño de los datos completos del ítem es WorkItemsService; aquí solo
/// se guarda lo necesario para calcular carga, saturación y orden de la lista.
/// </summary>
public class PendingWorkItem
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User? User { get; set; }

    public int WorkItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public RelevanceLevel Relevance { get; set; }

    /// <summary>
    /// Posición dentro de la lista de pendientes del usuario, recalculada
    /// explícitamente después de cada asignación o finalización.
    /// </summary>
    public int SortOrder { get; set; }
}
