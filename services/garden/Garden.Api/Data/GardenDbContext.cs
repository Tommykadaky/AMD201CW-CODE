using Garden.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Garden.Api.Data;

public class GardenDbContext(DbContextOptions<GardenDbContext> options) : DbContext(options)
{
    public DbSet<WateringDay> WateringDays => Set<WateringDay>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WateringDay>(e =>
        {
            e.ToTable("WateringDays");
            // Two-column key: one row per user per day (no duplicates possible)
            e.HasKey(w => new { w.UserId, w.Date });
        });
    }
}
