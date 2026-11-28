namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitProductImageConfiguration : IEntityTypeConfiguration<VfitProductImage>
{
    public void Configure(EntityTypeBuilder<VfitProductImage> builder)
    {
        builder.ToTable("ProductImages", "vfit");
        builder.HasOne<VfitProduct>().WithMany().HasForeignKey(row => row.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Property(row => row.ContentType).HasMaxLength(16);
    }
}
