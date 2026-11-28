namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitBillConfiguration : IEntityTypeConfiguration<VfitBill>
{
    public void Configure(EntityTypeBuilder<VfitBill> builder)
    {
        builder.ToTable("Bills", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.BillNumber }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.OrderId }).IsUnique().HasFilter("\"BillingStatus\" = 'Issued'");
        builder.HasIndex(row => new { row.TenantId, row.OrderCode, row.CustomerPhone });
        builder.HasIndex(row => new { row.TenantId, row.IssuedAtUtc });
        builder.HasMany(row => row.Details).WithOne().HasForeignKey(row => row.BillId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<VfitOrder>().WithMany().HasForeignKey(row => row.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.BillNumber).HasMaxLength(32);
        builder.Property(row => row.OrderCode).HasMaxLength(32);
        builder.Property(row => row.CustomerName).HasMaxLength(140);
        builder.Property(row => row.CustomerPhone).HasMaxLength(20);
        builder.Property(row => row.SubTotal).HasPrecision(18, 2);
        builder.Property(row => row.ShippingFee).HasPrecision(18, 2);
        builder.Property(row => row.DiscountAmount).HasPrecision(18, 2);
        builder.Property(row => row.VatRate).HasPrecision(5, 2);
        builder.Property(row => row.VatAmount).HasPrecision(18, 2);
        builder.Property(row => row.GrandTotal).HasPrecision(18, 2);
        builder.Property(row => row.PaidAmount).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
