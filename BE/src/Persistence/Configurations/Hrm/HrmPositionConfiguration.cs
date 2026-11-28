namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmPositionConfiguration : IEntityTypeConfiguration<HrmPosition>
{
    public void Configure(EntityTypeBuilder<HrmPosition> builder)
    {
        builder.ToTable("Positions", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasOne<HrmDepartment>().WithMany().HasForeignKey(row => row.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
