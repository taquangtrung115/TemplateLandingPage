namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmPunchConfiguration : IEntityTypeConfiguration<HrmPunch>
{
    public void Configure(EntityTypeBuilder<HrmPunch> builder)
    {
        builder.ToTable("Punches", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.RequestId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.WorkDate, row.PunchedAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.WorkDate });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmBranch>().WithMany().HasForeignKey(row => row.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Direction).HasMaxLength(40);
        builder.Property(row => row.Source).HasMaxLength(40);
    }
}
