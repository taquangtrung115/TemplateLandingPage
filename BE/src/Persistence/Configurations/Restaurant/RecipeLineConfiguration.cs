namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class RecipeLineConfiguration : IEntityTypeConfiguration<RecipeLine>
{
    public void Configure(EntityTypeBuilder<RecipeLine> builder)
    {
        builder.ToTable("RecipeLines", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.MenuItemId, row.IngredientId }).IsUnique();
        builder.Property(row => row.Quantity).HasPrecision(18, 3);
        builder.HasOne<MenuItem>().WithMany().HasForeignKey(row => row.MenuItemId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Ingredient>().WithMany().HasForeignKey(row => row.IngredientId).OnDelete(DeleteBehavior.Restrict);
    }
}
