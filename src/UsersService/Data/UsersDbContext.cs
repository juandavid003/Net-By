using Microsoft.EntityFrameworkCore;
using UsersService.Services;

namespace UsersService.Data;

public class UsersDbContext : DbContext
{
    public UsersDbContext(DbContextOptions<UsersDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<PendingWorkItem> PendingWorkItems => Set<PendingWorkItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<PendingWorkItem>()
            .HasOne(p => p.User)
            .WithMany(u => u.PendingItems)
            .HasForeignKey(p => p.UserId);
    }
}
