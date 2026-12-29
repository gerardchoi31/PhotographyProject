using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class RateConfiguration : IEntityTypeConfiguration<Rate>
{
    public void Configure(EntityTypeBuilder<Rate> builder)
    {
        builder.ToTable("Rates");
        builder.Property(r => r.Id).HasColumnName("RateID");
        builder.Property(r => r.PhotographerId).HasColumnName("PhotographerID");
        builder.Property(r => r.EventTypeId).HasColumnName("EventTypeID");
        builder.Property(r => r.Price).HasPrecision(10, 2);
    }
}
