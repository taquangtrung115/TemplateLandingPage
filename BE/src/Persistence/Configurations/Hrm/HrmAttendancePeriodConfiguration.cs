namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmAttendancePeriodConfiguration : IEntityTypeConfiguration<HrmAttendancePeriod>
{
    public void Configure(EntityTypeBuilder<HrmAttendancePeriod> builder)
    {
        builder.ToTable("AttendancePeriods", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.StartDate }).IsUnique();
        builder.Property(row => row.StandardDays).HasPrecision(18, 2);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
