namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class StockLineConfiguration : IEntityTypeConfiguration<StockLine>
{
    public void Configure(EntityTypeBuilder<StockLine> builder)
    {
        builder.ToTable("StockLines", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.StockDocumentId, row.IngredientId }).IsUnique();
        builder.Property(row => row.IngredientName).HasMaxLength(100);
        builder.Property(row => row.Unit).HasMaxLength(16);
        builder.Property(row => row.Delta).HasPrecision(18, 3);
        builder.Property(row => row.BalanceAfter).HasPrecision(18, 3);
        builder.HasOne<StockDocument>().WithMany().HasForeignKey(row => row.StockDocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(row => row.IngredientId).OnDelete(DeleteBehavior.Restrict);
    }
}
