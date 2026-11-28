namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("Ingredients", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(24);
        builder.Property(row => row.Name).HasMaxLength(100);
        builder.Property(row => row.Unit).HasMaxLength(16);
        builder.Property(row => row.OnHand).HasPrecision(18, 3);
        builder.Property(row => row.ReorderLevel).HasPrecision(18, 3);
    }
}
