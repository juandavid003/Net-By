using UsersService.Models;

namespace UsersService.Data;

public class UsersDataStore
{
    private readonly List<User> _users = new();
    private readonly object _lock = new();

    public UsersDataStore()
    {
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
