namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmLaborContractConfiguration : IEntityTypeConfiguration<HrmLaborContract>
{
    public void Configure(EntityTypeBuilder<HrmLaborContract> builder)
    {
        builder.ToTable("LaborContracts", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.ContractNumber }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.EffectiveFrom });
        builder.HasIndex(row => new { row.TenantId, row.Status, row.EffectiveTo });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.ContractNumber).HasMaxLength(80);
        builder.Property(row => row.ContractType).HasMaxLength(40);
        builder.Property(row => row.BaseSalary).HasPrecision(18, 2);
        builder.Property(row => row.InsuranceSalary).HasPrecision(18, 2);
        builder.Property(row => row.TaxMethod).HasMaxLength(40);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Note).HasMaxLength(1000);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
