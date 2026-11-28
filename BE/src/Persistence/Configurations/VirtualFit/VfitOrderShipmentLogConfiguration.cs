namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitOrderShipmentLogConfiguration : IEntityTypeConfiguration<VfitOrderShipmentLog>
{
    public void Configure(EntityTypeBuilder<VfitOrderShipmentLog> builder)
    {
        builder.ToTable("OrderShipmentLogs", "vfit");
        builder.Property(row => row.TrackingNumber).HasMaxLength(80);
    }
}
