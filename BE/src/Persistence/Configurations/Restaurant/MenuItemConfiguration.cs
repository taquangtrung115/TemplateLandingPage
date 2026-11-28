namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.CategoryId, row.Name }).IsUnique();
        builder.Property(row => row.Name).HasMaxLength(100);
        builder.Property(row => row.Description).HasMaxLength(400);
        builder.Property(row => row.ImagePath).HasMaxLength(240);
        builder.HasOne<MenuCategory>().WithMany().HasForeignKey(row => row.CategoryId).OnDelete(DeleteBehavior.Restrict);
    }
}
