namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmStatutoryRuleConfiguration : IEntityTypeConfiguration<HrmStatutoryRule>
{
    public void Configure(EntityTypeBuilder<HrmStatutoryRule> builder)
    {
        builder.ToTable("StatutoryRules", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EffectiveFrom }).IsUnique();
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.ReferenceWage).HasPrecision(18, 2);
        builder.Property(row => row.MinWage1).HasPrecision(18, 2);
        builder.Property(row => row.MinWage2).HasPrecision(18, 2);
        builder.Property(row => row.MinWage3).HasPrecision(18, 2);
        builder.Property(row => row.MinWage4).HasPrecision(18, 2);
        builder.Property(row => row.PersonalDeduction).HasPrecision(18, 2);
        builder.Property(row => row.DependentDeduction).HasPrecision(18, 2);
        builder.Property(row => row.FlatTaxThreshold).HasPrecision(18, 2);
        builder.Property(row => row.EmployeeSocialRate).HasPrecision(8, 5);
        builder.Property(row => row.EmployeeHealthRate).HasPrecision(8, 5);
        builder.Property(row => row.EmployeeUnemploymentRate).HasPrecision(8, 5);
        builder.Property(row => row.EmployerSocialRate).HasPrecision(8, 5);
        builder.Property(row => row.EmployerHealthRate).HasPrecision(8, 5);
        builder.Property(row => row.EmployerUnemploymentRate).HasPrecision(8, 5);
        builder.Property(row => row.UnionRate).HasPrecision(8, 5);
        builder.Property(row => row.PitBrackets).HasColumnType("jsonb");
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
