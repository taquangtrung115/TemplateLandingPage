namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmAnnouncementConfiguration : IEntityTypeConfiguration<HrmAnnouncement>
{
    public void Configure(EntityTypeBuilder<HrmAnnouncement> builder)
    {
        builder.ToTable("Announcements", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.PublishedAtUtc });
        builder.Property(row => row.Title).HasMaxLength(160);
        builder.Property(row => row.Summary).HasMaxLength(1000);
        builder.Property(row => row.Category).HasMaxLength(40);
    }
}
