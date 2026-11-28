namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmPayslipConfiguration : IEntityTypeConfiguration<HrmPayslip>
{
    public void Configure(EntityTypeBuilder<HrmPayslip> builder)
    {
        builder.ToTable("Payslips", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.PeriodId, row.EmployeeId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId });
        builder.HasOne<HrmPayrollPeriod>().WithMany().HasForeignKey(row => row.PeriodId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.EmployeeCode).HasMaxLength(80);
        builder.Property(row => row.EmployeeName).HasMaxLength(160);
        builder.Property(row => row.StandardDays).HasPrecision(18, 2);
        builder.Property(row => row.PaidDays).HasPrecision(18, 2);
        builder.Property(row => row.BaseSalary).HasPrecision(18, 2);
        builder.Property(row => row.OvertimePay).HasPrecision(18, 2);
        builder.Property(row => row.OvertimeExempt).HasPrecision(18, 2);
        builder.Property(row => row.Gross).HasPrecision(18, 2);
        builder.Property(row => row.InsuranceBase).HasPrecision(18, 2);
        builder.Property(row => row.EmployeeInsurance).HasPrecision(18, 2);
        builder.Property(row => row.EmployeeSocial).HasPrecision(18, 2);
        builder.Property(row => row.EmployeeHealth).HasPrecision(18, 2);
        builder.Property(row => row.EmployeeUnemployment).HasPrecision(18, 2);
        builder.Property(row => row.WelfarePay).HasPrecision(18, 2);
        builder.Property(row => row.EmployerInsurance).HasPrecision(18, 2);
        builder.Property(row => row.UnionFee).HasPrecision(18, 2);
        builder.Property(row => row.Tax).HasPrecision(18, 2);
        builder.Property(row => row.Net).HasPrecision(18, 2);
        builder.Property(row => row.EmployerCost).HasPrecision(18, 2);
    }
}
