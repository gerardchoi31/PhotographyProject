using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class PictureConfiguration : IEntityTypeConfiguration<Picture>
{
    public void Configure(EntityTypeBuilder<Picture> builder)
    {
        builder.ToTable("Pictures");
        builder.Property(p => p.Id).HasColumnName("PictureID");
        builder.Property(p => p.PhotographerId).HasColumnName("PhotographerID");
        builder.Property(p => p.Title).HasMaxLength(100);
        builder.HasOne(p => p.Photographer).WithMany().HasForeignKey(p => p.PhotographerId);
    }
}
