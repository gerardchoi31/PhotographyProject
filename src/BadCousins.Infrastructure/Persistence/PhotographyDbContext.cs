using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BadCousins.Infrastructure.Persistence;

internal sealed class PhotographyDbContext(DbContextOptions<PhotographyDbContext> options) : DbContext(options)
{
    public DbSet<Picture> Pictures => Set<Picture>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PhotographyDbContext).Assembly);
}
