namespace UsersService.Services;

/// <summary>
/// Referencia de control de un usuario que existe en otro sistema.
/// Este microservicio no administra identidad/autenticación, solo el
/// conteo y seguimiento de ítems de trabajo asignados a ese username.
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public int CompletedCount { get; set; }

    public List<PendingWorkItem> PendingItems { get; set; } = new();
}
