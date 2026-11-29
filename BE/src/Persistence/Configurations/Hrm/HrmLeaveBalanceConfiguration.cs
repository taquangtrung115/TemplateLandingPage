namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmLeaveBalanceConfiguration : IEntityTypeConfiguration<HrmLeaveBalance>
{
    public void Configure(EntityTypeBuilder<HrmLeaveBalance> builder)
    {
        builder.ToTable("LeaveBalances", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.Year }).IsUnique();
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.EntitledDays).HasPrecision(18, 2);
        builder.Property(row => row.UsedDays).HasPrecision(18, 2);
        builder.Property(row => row.CompensatoryEntitledDays).HasPrecision(18, 2);
        builder.Property(row => row.CompensatoryUsedDays).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
