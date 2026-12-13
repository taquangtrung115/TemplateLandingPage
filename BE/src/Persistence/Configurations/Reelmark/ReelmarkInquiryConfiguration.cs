namespace OnePortal.Persistence.Configurations.Reelmark;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Reelmark;

public sealed class ReelmarkInquiryConfiguration : IEntityTypeConfiguration<ReelmarkInquiry>
{
    public void Configure(EntityTypeBuilder<ReelmarkInquiry> builder)
    {
        builder.ToTable("Inquiries", "reelmark");
        builder.HasIndex(row => new { row.TenantId, row.RequestId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.CreatedAtUtc, row.Id });
        builder.Property(row => row.Status).HasMaxLength(16).HasDefaultValue("New");
        builder.Property(row => row.Revision).IsConcurrencyToken();
        builder.Property(row => row.Name).HasMaxLength(100);
        builder.Property(row => row.Email).HasMaxLength(150);
        builder.Property(row => row.Phone).HasMaxLength(20);
        builder.Property(row => row.Company).HasMaxLength(150);
        builder.Property(row => row.Need).HasMaxLength(40);
        builder.Property(row => row.ProductName).HasMaxLength(250);
        builder.Property(row => row.Message).HasMaxLength(1500);
    }
}
