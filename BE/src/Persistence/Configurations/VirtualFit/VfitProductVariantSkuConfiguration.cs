namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitProductVariantSkuConfiguration : IEntityTypeConfiguration<VfitProductVariantSku>
{
    public void Configure(EntityTypeBuilder<VfitProductVariantSku> builder)
    {
        builder.ToTable("ProductVariantSkus", "vfit", table => table.HasCheckConstraint("CK_VfitSku_Stock", "\"StockQty\" >= 0 AND \"ReservedQty\" >= 0 AND \"ReservedQty\" <= \"StockQty\" AND \"ReorderPoint\" >= 0 AND \"AverageCost\" >= 0"));
        builder.HasIndex(row => new { row.TenantId, row.SkuCode }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.ProductId, row.Size, row.ColorName }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.ProductId, row.IsActive });
        builder.HasOne<VfitProduct>().WithMany().HasForeignKey(row => row.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.SkuCode).HasMaxLength(48);
        builder.Property(row => row.Size).HasMaxLength(24);
        builder.Property(row => row.ColorName).HasMaxLength(50);
        builder.Property(row => row.ColorHex).HasMaxLength(7);
        builder.Property(row => row.AverageCost).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
        builder.Ignore(row => row.AvailableQty);
    }
}
