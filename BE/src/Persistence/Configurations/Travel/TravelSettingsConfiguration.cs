namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelSettingsConfiguration : IEntityTypeConfiguration<TravelSettings>
{
    public void Configure(EntityTypeBuilder<TravelSettings> builder)
    {
        builder.ToTable("Settings", "travel");
        builder.HasIndex(row => row.TenantId).IsUnique();
    }
}
