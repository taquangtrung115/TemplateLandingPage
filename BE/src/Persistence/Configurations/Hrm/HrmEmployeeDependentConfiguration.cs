namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmEmployeeDependentConfiguration : IEntityTypeConfiguration<HrmEmployeeDependent>
{
    public void Configure(EntityTypeBuilder<HrmEmployeeDependent> builder)
    {
        builder.ToTable("EmployeeDependents", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.EffectiveFrom });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.FullName).HasMaxLength(160);
        builder.Property(row => row.Relationship).HasMaxLength(40);
    }
}
