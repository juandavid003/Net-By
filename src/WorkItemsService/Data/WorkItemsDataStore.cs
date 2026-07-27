using WorkItemsService.Services;

namespace WorkItemsService.Data;

/// <summary>
/// Almacén en memoria de los ítems de trabajo. No hay base de datos real:
/// basta con conservar el estado mientras el proceso está corriendo. Vive
/// como singleton para que los datos persistan entre requests.
/// </summary>
public class WorkItemsDataStore
{
    private readonly List<WorkItem> _items = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    public WorkItem Add(WorkItem item)
    {
        lock (_lock)
        {
            item.Id = _nextId++;
            _items.Add(item);
            return item;
        }
    }

    public List<WorkItem> GetAll()
    {
        lock (_lock)
        {
            return _items.ToList();
        }
    }

    public WorkItem? FindById(int id)
    {
        lock (_lock)
        {
            return _items.FirstOrDefault(w => w.Id == id);
        }
    }

    public List<WorkItem> GetByUsername(string username)
    {
        lock (_lock)
        {
            return _items.Where(w => w.AssignedUsername == username).ToList();
        }
    }
}
