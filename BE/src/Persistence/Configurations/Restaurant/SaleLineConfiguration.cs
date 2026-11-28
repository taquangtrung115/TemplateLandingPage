namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class SaleLineConfiguration : IEntityTypeConfiguration<SaleLine>
{
    public void Configure(EntityTypeBuilder<SaleLine> builder)
    {
        builder.ToTable("SaleLines", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.StockDocumentId, row.MenuItemId }).IsUnique();
        builder.Property(row => row.MenuItemName).HasMaxLength(100);
        builder.HasOne<StockDocument>().WithMany().HasForeignKey(row => row.StockDocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(row => row.MenuItemId).OnDelete(DeleteBehavior.Restrict);
    }
}
