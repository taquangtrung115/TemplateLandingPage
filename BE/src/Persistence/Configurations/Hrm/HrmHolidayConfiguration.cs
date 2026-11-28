namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmHolidayConfiguration : IEntityTypeConfiguration<HrmHoliday>
{
    public void Configure(EntityTypeBuilder<HrmHoliday> builder)
    {
        builder.ToTable("Holidays", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.HolidayDate }).IsUnique();
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
