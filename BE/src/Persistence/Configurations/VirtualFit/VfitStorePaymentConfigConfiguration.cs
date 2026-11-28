namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitStorePaymentConfigConfiguration : IEntityTypeConfiguration<VfitStorePaymentConfig>
{
    public void Configure(EntityTypeBuilder<VfitStorePaymentConfig> builder)
    {
        builder.ToTable("StorePaymentConfigs", "vfit");
        builder.HasIndex(row => row.TenantId).IsUnique();
        builder.Property(row => row.StoreName).HasMaxLength(140);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
