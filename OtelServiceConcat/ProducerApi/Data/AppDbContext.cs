using Microsoft.EntityFrameworkCore;
using ProducerApi.Models;

namespace ProducerApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<DataItem> DataItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<DataItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Category).HasMaxLength(100);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => e.IsActive);
        });

        // Seed some initial data with fixed dates for consistency
        var baseDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        modelBuilder.Entity<DataItem>().HasData(
            new DataItem 
            { 
                Id = 1, 
                Name = "Temperature Sensor A", 
                Description = "Main building temperature sensor", 
                Value = 22.5, 
                Category = "Temperature",
                CreatedAt = baseDate.AddDays(-10), 
                LastUpdated = baseDate,
                IsActive = true
            },
            new DataItem 
            { 
                Id = 2, 
                Name = "Pressure Gauge B", 
                Description = "Production line pressure gauge", 
                Value = 101.3, 
                Category = "Pressure",
                CreatedAt = baseDate.AddDays(-8), 
                LastUpdated = baseDate,
                IsActive = true
            },
            new DataItem 
            { 
                Id = 3, 
                Name = "Flow Meter C", 
                Description = "Water flow meter", 
                Value = 45.7, 
                Category = "Flow",
                CreatedAt = baseDate.AddDays(-5), 
                LastUpdated = baseDate,
                IsActive = false
            }
        );
    }
}