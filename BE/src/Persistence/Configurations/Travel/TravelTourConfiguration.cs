namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelTourConfiguration : IEntityTypeConfiguration<TravelTour>
{
    public void Configure(EntityTypeBuilder<TravelTour> builder)
    {
        builder.ToTable("Tours", "travel");
        builder.HasIndex(row => new { row.TenantId, row.Slug }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.IsPublished, row.Country });
        builder.Property(row => row.Slug).HasMaxLength(100);
    }
}
