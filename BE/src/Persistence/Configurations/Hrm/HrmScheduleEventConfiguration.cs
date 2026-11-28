namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmScheduleEventConfiguration : IEntityTypeConfiguration<HrmScheduleEvent>
{
    public void Configure(EntityTypeBuilder<HrmScheduleEvent> builder)
    {
        builder.ToTable("ScheduleEvents", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EventDate, row.StartTime });
        builder.Property(row => row.Title).HasMaxLength(160);
        builder.Property(row => row.Description).HasMaxLength(4000);
        builder.Property(row => row.Priority).HasMaxLength(40);
    }
}
