namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmPayrollPeriodConfiguration : IEntityTypeConfiguration<HrmPayrollPeriod>
{
    public void Configure(EntityTypeBuilder<HrmPayrollPeriod> builder)
    {
        builder.ToTable("PayrollPeriods", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.AttendancePeriodId }).IsUnique();
        builder.HasOne<HrmAttendancePeriod>().WithMany().HasForeignKey(row => row.AttendancePeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmStatutoryRule>().WithMany().HasForeignKey(row => row.StatutoryRuleId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
