using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class EventTypeConfiguration : IEntityTypeConfiguration<EventType>
{
    public void Configure(EntityTypeBuilder<EventType> builder)
    {
        builder.ToTable("EventType");
        builder.Property(e => e.Id).HasColumnName("EventTypeID");
        builder.Property(e => e.PhotographerId).HasColumnName("PhotographerID");
        builder.Property(e => e.Name).HasMaxLength(100);

        // The foreign key covers both columns, so a rate and its event type have the same photographer.
        builder.HasOne(e => e.Rate).WithOne()
            .HasForeignKey<Rate>(r => new { r.EventTypeId, r.PhotographerId })
            .HasPrincipalKey<EventType>(e => new { e.Id, e.PhotographerId });
    }
}
