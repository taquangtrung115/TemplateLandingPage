namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmReviewCycleConfiguration : IEntityTypeConfiguration<HrmReviewCycle>
{
    public void Configure(EntityTypeBuilder<HrmReviewCycle> builder)
    {
        builder.ToTable("ReviewCycles", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Status, row.DueDate });
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.CriteriaJson).HasColumnType("jsonb").HasDefaultValue("[]");
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
