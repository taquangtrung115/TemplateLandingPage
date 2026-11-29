namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmLeavePolicyConfiguration : IEntityTypeConfiguration<HrmLeavePolicy>
{
    public void Configure(EntityTypeBuilder<HrmLeavePolicy> builder)
    {
        builder.ToTable("LeavePolicies", "hrm");
        builder.HasIndex(row => row.TenantId).IsUnique();
        builder.Property(row => row.AnnualDays).HasPrecision(18, 2);
        builder.Property(row => row.CarryoverLimit).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
