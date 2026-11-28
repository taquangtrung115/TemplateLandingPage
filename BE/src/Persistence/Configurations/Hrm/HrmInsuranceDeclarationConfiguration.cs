namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmInsuranceDeclarationConfiguration : IEntityTypeConfiguration<HrmInsuranceDeclaration>
{
    public void Configure(EntityTypeBuilder<HrmInsuranceDeclaration> builder)
    {
        builder.ToTable("InsuranceDeclarations", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId, row.EffectiveDate, row.Action }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.EffectiveDate, row.Status });
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.Action).HasMaxLength(40);
        builder.Property(row => row.Status).HasMaxLength(20);
        builder.Property(row => row.Reason).HasMaxLength(1000);
        builder.Property(row => row.OldSalary).HasPrecision(18, 2);
        builder.Property(row => row.NewSalary).HasPrecision(18, 2);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
