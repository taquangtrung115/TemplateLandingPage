namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmTimesheetConfiguration : IEntityTypeConfiguration<HrmTimesheet>
{
    public void Configure(EntityTypeBuilder<HrmTimesheet> builder)
    {
        builder.ToTable("Timesheets", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.PeriodId, row.EmployeeId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId });
        builder.HasOne<HrmAttendancePeriod>().WithMany().HasForeignKey(row => row.PeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.PaidDays).HasPrecision(18, 2);
        builder.Property(row => row.OvertimeHours).HasPrecision(18, 2);
        builder.Property(row => row.UnpaidDays).HasPrecision(18, 2);
    }
}
