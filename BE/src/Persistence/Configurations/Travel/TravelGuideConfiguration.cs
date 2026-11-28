namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelGuideConfiguration : IEntityTypeConfiguration<TravelGuide>
{
    public void Configure(EntityTypeBuilder<TravelGuide> builder)
    {
        builder.ToTable("Guides", "travel");
        builder.HasIndex(row => new { row.TenantId, row.IsActive });
    }
}
