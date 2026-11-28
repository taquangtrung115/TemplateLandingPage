namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitCategoryConfiguration : IEntityTypeConfiguration<VfitCategory>
{
    public void Configure(EntityTypeBuilder<VfitCategory> builder)
    {
        builder.ToTable("Categories", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.Slug }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.IsActive, row.SortOrder, row.Id });
        builder.Property(row => row.Slug).HasMaxLength(100);
        builder.Property(row => row.Name).HasMaxLength(140);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
