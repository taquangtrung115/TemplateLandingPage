namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitInventoryLedgerConfiguration : IEntityTypeConfiguration<VfitInventoryLedger>
{
    public void Configure(EntityTypeBuilder<VfitInventoryLedger> builder)
    {
        builder.ToTable("InventoryLedger", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.SkuCode, row.CreatedAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.CreatedAtUtc });
        builder.HasOne<VfitProductVariantSku>().WithMany().HasForeignKey(row => row.VariantSkuId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.SkuCode).HasMaxLength(48);
        builder.Property(row => row.ReferenceCode).HasMaxLength(32);
    }
}
