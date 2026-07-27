using UsersService.Services;

namespace UsersService.Data;

/// <summary>
/// Almacén en memoria de los usuarios de referencia. No hay base de datos
/// real: los usuarios ya existen en otro sistema (según el caso de negocio),
/// aquí solo se guarda la referencia por username y su carga de ítems
/// mientras el proceso está corriendo. Vive como singleton para que los
/// datos persistan entre requests.
/// </summary>
public class UsersDataStore
{
    private readonly List<User> _users = new();
    private readonly object _lock = new();

    public UsersDataStore()
    {
        // Usuarios de ejemplo para poder probar la distribución de inmediato.
        _users.Add(new User { Username = "user.a" });
        _users.Add(new User { Username = "user.b" });
        _users.Add(new User { Username = "user.c" });
    }

    public List<User> GetAll()
    {
        lock (_lock)
        {
            return _users.ToList();
        }
    }

    public User? FindByUsername(string username)
    {
        lock (_lock)
        {
            return _users.FirstOrDefault(u => u.Username == username);
        }
    }

    public User GetOrAdd(string username)
    {
        lock (_lock)
        {
            var existing = _users.FirstOrDefault(u => u.Username == username);
            if (existing is not null)
            {
                return existing;
            }

            var user = new User { Username = username };
            _users.Add(user);
            return user;
        }
    }
}
