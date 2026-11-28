namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmDepartmentConfiguration : IEntityTypeConfiguration<HrmDepartment>
{
    public void Configure(EntityTypeBuilder<HrmDepartment> builder)
    {
        builder.ToTable("Departments", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasOne<HrmBranch>().WithMany().HasForeignKey(row => row.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmDepartment>().WithMany().HasForeignKey(row => row.ParentDepartmentId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
