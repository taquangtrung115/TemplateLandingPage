namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmJobPostingConfiguration : IEntityTypeConfiguration<HrmJobPosting>
{
    public void Configure(EntityTypeBuilder<HrmJobPosting> builder)
    {
        builder.ToTable("JobPostings", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Slug }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Status, row.Deadline });
        builder.HasOne<HrmDepartment>().WithMany().HasForeignKey(row => row.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmBranch>().WithMany().HasForeignKey(row => row.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Slug).HasMaxLength(80);
        builder.Property(row => row.Title).HasMaxLength(160);
        builder.Property(row => row.Description).HasMaxLength(4000);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
