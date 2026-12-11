using MachineMonitoring.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace MachineMonitoring.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<MetricsHistory> MetricsHistory => Set<MetricsHistory>();
    public DbSet<DriveHistory> DriveHistory => Set<DriveHistory>();
    public DbSet<ProjectHistory> ProjectHistory => Set<ProjectHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<MetricsHistory>()
            .HasIndex(m => new { m.MachineId, m.Timestamp });

        modelBuilder.Entity<DriveHistory>()
            .HasIndex(d => new { d.MachineId, d.Timestamp });

        modelBuilder.Entity<ProjectHistory>()
            .HasIndex(p => new { p.MachineId, p.Timestamp });

        // Value converter to ensure DateTime values read from SQL Server DATETIME2 
        // carry the DateTimeKind.Utc flag so System.Text.Json appends 'Z'
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            v => v.ToUniversalTime(),
            v => DateTime.SpecifyKind(v, DateTimeKind.Utc)
        );

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(utcConverter);
                }
            }
        }
    }
}