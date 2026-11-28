namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitStockReceiptItemConfiguration : IEntityTypeConfiguration<VfitStockReceiptItem>
{
    public void Configure(EntityTypeBuilder<VfitStockReceiptItem> builder)
    {
        builder.ToTable("StockReceiptItems", "vfit");
        builder.HasOne<VfitProductVariantSku>().WithMany().HasForeignKey(row => row.VariantSkuId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VfitProduct>().WithMany().HasForeignKey(row => row.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.SkuCode).HasMaxLength(48);
        builder.Property(row => row.Size).HasMaxLength(24);
        builder.Property(row => row.ColorName).HasMaxLength(50);
        builder.Property(row => row.UnitCost).HasPrecision(18, 2);
        builder.Property(row => row.LineTotal).HasPrecision(18, 2);
    }
}
