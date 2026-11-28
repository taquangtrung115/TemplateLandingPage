namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmPerformanceReviewConfiguration : IEntityTypeConfiguration<HrmPerformanceReview>
{
    public void Configure(EntityTypeBuilder<HrmPerformanceReview> builder)
    {
        builder.ToTable("PerformanceReviews", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.CycleId, row.EmployeeId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId });
        builder.HasOne<HrmReviewCycle>().WithMany().HasForeignKey(row => row.CycleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.SelfScore).HasPrecision(18, 2);
        builder.Property(row => row.ManagerScore).HasPrecision(18, 2);
        builder.Property(row => row.SelfBreakdownJson).HasColumnType("jsonb").HasDefaultValue("[]");
        builder.Property(row => row.ManagerBreakdownJson).HasColumnType("jsonb").HasDefaultValue("[]");
        builder.Property(row => row.Feedback).HasMaxLength(1000);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
