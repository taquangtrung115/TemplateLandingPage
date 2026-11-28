namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class RestaurantProfileConfiguration : IEntityTypeConfiguration<RestaurantProfile>
{
    public void Configure(EntityTypeBuilder<RestaurantProfile> builder)
    {
        builder.ToTable("Profiles", "restaurant");
        builder.HasIndex(row => row.TenantId).IsUnique();
        builder.Property(row => row.Name).HasMaxLength(100);
        builder.Property(row => row.Address).HasMaxLength(240);
        builder.Property(row => row.Phone).HasMaxLength(24);
    }
}
