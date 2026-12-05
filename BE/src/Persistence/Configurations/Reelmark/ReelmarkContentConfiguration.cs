namespace OnePortal.Persistence.Configurations.Reelmark;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Reelmark;

public sealed class ReelmarkContentConfiguration : IEntityTypeConfiguration<ReelmarkContent>
{
    public void Configure(EntityTypeBuilder<ReelmarkContent> builder)
    {
        builder.ToTable("Content", "reelmark");
        builder.HasIndex(row => row.TenantId).IsUnique();
        builder.Property(row => row.RecipesJson).HasColumnType("jsonb");
        builder.Property(row => row.PartnersJson).HasColumnType("jsonb");
        builder.Property(row => row.ProductImagesJson).HasColumnType("jsonb");
        builder.Property(row => row.ZaloQrImageUrl).HasMaxLength(1000);
        builder.Property(row => row.ZaloUrl).HasMaxLength(1000);
        builder.Property(row => row.FacebookUrl).HasMaxLength(1000);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
