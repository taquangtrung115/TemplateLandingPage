namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmBenefitPolicyConfiguration : IEntityTypeConfiguration<HrmBenefitPolicy>
{
    public void Configure(EntityTypeBuilder<HrmBenefitPolicy> builder)
    {
        builder.ToTable("BenefitPolicies", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Amount).HasPrecision(18, 2);
        builder.Property(row => row.PayoutMode).HasMaxLength(20);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
