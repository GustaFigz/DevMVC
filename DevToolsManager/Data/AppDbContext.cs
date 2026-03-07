using Microsoft.EntityFrameworkCore;
using DevToolsManager.Models;

namespace DevToolsManager.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products { get; set; }
    public DbSet<License> Licenses { get; set; }
    public DbSet<AppUser> Users { get; set; }
    public DbSet<OperationLog> OperationLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Name);
        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Category);
        modelBuilder.Entity<License>()
            .HasIndex(l => l.SoftwareName);
        modelBuilder.Entity<OperationLog>()
            .HasIndex(o => o.Timestamp);
    }
}
