namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitOrderConfiguration : IEntityTypeConfiguration<VfitOrder>
{
    public void Configure(EntityTypeBuilder<VfitOrder> builder)
    {
        builder.ToTable("Orders", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.OrderCode }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.CheckoutRequestId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.CreatedAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.OrderStatus, row.CreatedAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.PaymentStatus, row.PaidAtUtc });
        builder.HasMany(row => row.Items).WithOne().HasForeignKey(row => row.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(row => row.ShipmentLogs).WithOne().HasForeignKey(row => row.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(row => row.OrderCode).HasMaxLength(32);
        builder.Property(row => row.CustomerName).HasMaxLength(140);
        builder.Property(row => row.CustomerPhone).HasMaxLength(20);
        builder.Property(row => row.CustomerEmail).HasMaxLength(254);
        builder.Property(row => row.TrackingNumber).HasMaxLength(80);
        builder.Property(row => row.ShippingFee).HasPrecision(18, 2);
        builder.Property(row => row.SubTotal).HasPrecision(18, 2);
        builder.Property(row => row.DiscountTotal).HasPrecision(18, 2);
        builder.Property(row => row.GrandTotal).HasPrecision(18, 2);
        builder.HasIndex(row => new { row.TenantId, row.HoldUntilUtc });
        builder.Property(row => row.RefundReference).HasMaxLength(100);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
