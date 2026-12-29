using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> builder)
    {
        builder.ToTable("Schedules");
        builder.Property(s => s.Id).HasColumnName("ScheduleID");
        builder.Property(s => s.CustomerId).HasColumnName("CustomerID");
        builder.Property(s => s.PhotographerId).HasColumnName("PhotographerID");
        builder.Property(s => s.Date).HasColumnName("ScheduleDate");
        builder.Property(s => s.StartTime).HasColumnName("ScheduleTime").HasPrecision(0);
        builder.Property(s => s.EndTime).HasColumnName("ScheduleEndTime").HasPrecision(0);
        builder.Property(s => s.CancelledAt).HasPrecision(0);
        builder.Property(s => s.ApprovedAt).HasPrecision(0);
        builder.Property(s => s.Price).HasPrecision(10, 2);
        builder.HasOne(s => s.Customer).WithMany().HasForeignKey(s => s.CustomerId);
    }
}
