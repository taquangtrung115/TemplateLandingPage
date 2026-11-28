namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitProductConfiguration : IEntityTypeConfiguration<VfitProduct>
{
    public void Configure(EntityTypeBuilder<VfitProduct> builder)
    {
        builder.ToTable("Products", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Slug }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.IsActive, row.CategoryId, row.SortOrder, row.Id });
        builder.HasOne<VfitCategory>().WithMany().HasForeignKey(row => row.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Code).HasMaxLength(40);
        builder.Property(row => row.Slug).HasMaxLength(100);
        builder.Property(row => row.Name).HasMaxLength(140);
        builder.Property(row => row.BasePrice).HasPrecision(18, 2);
        builder.Property(row => row.CompareAtPrice).HasPrecision(18, 2);
        builder.Property(row => row.GalleryJson).HasColumnType("jsonb");
        builder.Property(row => row.ColorsJson).HasColumnType("jsonb");
        builder.Property(row => row.SizesJson).HasColumnType("jsonb");
        builder.Property(row => row.TryOnGarmentX).HasPrecision(6, 2);
        builder.Property(row => row.TryOnGarmentY).HasPrecision(6, 2);
        builder.Property(row => row.TryOnModelX).HasPrecision(6, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
