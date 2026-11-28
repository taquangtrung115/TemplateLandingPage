namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelGuideBlockConfiguration : IEntityTypeConfiguration<TravelGuideBlock>
{
    public void Configure(EntityTypeBuilder<TravelGuideBlock> builder)
    {
        builder.ToTable("GuideBlocks", "travel");
        builder.HasIndex(row => new { row.TenantId, row.GuideId, row.StartsAtUtc });
        builder.HasOne<TravelGuide>().WithMany().HasForeignKey(row => row.GuideId).OnDelete(DeleteBehavior.Restrict);
    }
}
