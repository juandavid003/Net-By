using Microsoft.EntityFrameworkCore;
using WorkItemsService.Services;

namespace WorkItemsService.Data;

public class WorkItemsDbContext : DbContext
{
    public WorkItemsDbContext(DbContextOptions<WorkItemsDbContext> options) : base(options)
    {
    }

    public DbSet<WorkItem> WorkItems => Set<WorkItem>();
}
