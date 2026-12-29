using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PhotographyDbContext(DbContextOptions<PhotographyDbContext> options) : DbContext(options)
{
    public DbSet<Photographer> Photographers => Set<Photographer>();

    public DbSet<Picture> Pictures => Set<Picture>();

    public DbSet<Schedule> Schedules => Set<Schedule>();

    public DbSet<EventType> EventTypes => Set<EventType>();

    public DbSet<QRCode> QRCodes => Set<QRCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PhotographyDbContext).Assembly);
}
