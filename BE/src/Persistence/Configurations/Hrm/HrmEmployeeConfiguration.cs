namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmEmployeeConfiguration : IEntityTypeConfiguration<HrmEmployee>
{
    public void Configure(EntityTypeBuilder<HrmEmployee> builder)
    {
        builder.ToTable("Employees", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeCode }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.WorkEmail }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.UserId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.DepartmentId, row.Status });
        builder.HasOne<HrmBranch>().WithMany().HasForeignKey(row => row.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmDepartment>().WithMany().HasForeignKey(row => row.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmPosition>().WithMany().HasForeignKey(row => row.PositionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.ManagerId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(row => row.EmployeeCode).HasMaxLength(80);
        builder.Property(row => row.FullName).HasMaxLength(160);
        builder.Property(row => row.WorkEmail).HasMaxLength(254);
        builder.Property(row => row.PhoneNumber).HasMaxLength(40);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
