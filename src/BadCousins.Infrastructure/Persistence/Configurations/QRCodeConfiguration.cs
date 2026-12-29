using BadCousins.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BadCousins.Infrastructure.Persistence.Configurations;

internal sealed class QRCodeConfiguration : IEntityTypeConfiguration<QRCode>
{
    public void Configure(EntityTypeBuilder<QRCode> builder)
    {
        builder.ToTable("QRCodes");
        builder.Property(q => q.Id).HasColumnName("QRCodeID");
        builder.Property(q => q.PhotographerId).HasColumnName("PhotographerID");
        builder.Property(q => q.PaymentType).HasMaxLength(50);
        builder.Property(q => q.AccountName).HasMaxLength(100);
    }
}
