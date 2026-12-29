using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class PhotographerConfiguration : IEntityTypeConfiguration<Photographer>
{
    public void Configure(EntityTypeBuilder<Photographer> builder)
    {
        builder.ToTable("Photographers");
        builder.Property(p => p.Id).HasColumnName("PhotographerID");
        builder.Property(p => p.FirstName).HasMaxLength(50);
        builder.Property(p => p.LastName).HasMaxLength(50);
        builder.Property(p => p.Email).HasMaxLength(255);
        builder.Property(p => p.Phone).HasMaxLength(20);
        builder.Property(p => p.FacebookAccount).HasMaxLength(255);
        builder.Property(p => p.Location).HasMaxLength(255);
        builder.Property(p => p.PasswordHash).HasMaxLength(256);
    }
}
