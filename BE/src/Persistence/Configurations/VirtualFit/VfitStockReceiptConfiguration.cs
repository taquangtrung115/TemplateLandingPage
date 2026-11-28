namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitStockReceiptConfiguration : IEntityTypeConfiguration<VfitStockReceipt>
{
    public void Configure(EntityTypeBuilder<VfitStockReceipt> builder)
    {
        builder.ToTable("StockReceipts", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.ReceiptCode }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Status, row.CreatedAtUtc });
        builder.HasMany(row => row.Items).WithOne().HasForeignKey(row => row.ReceiptId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(row => row.ReceiptCode).HasMaxLength(32);
        builder.Property(row => row.TotalCost).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
