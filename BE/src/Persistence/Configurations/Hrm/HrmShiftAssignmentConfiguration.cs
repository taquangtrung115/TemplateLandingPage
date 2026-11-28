namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmShiftAssignmentConfiguration : IEntityTypeConfiguration<HrmShiftAssignment>
{
    public void Configure(EntityTypeBuilder<HrmShiftAssignment> builder)
    {
        builder.ToTable("ShiftAssignments", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.WorkDate }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.WorkDate });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmShiftDefinition>().WithMany().HasForeignKey(row => row.ShiftId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
