namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmInsuranceProfileConfiguration : IEntityTypeConfiguration<HrmInsuranceProfile>
{
    public void Configure(EntityTypeBuilder<HrmInsuranceProfile> builder)
    {
        builder.ToTable("InsuranceProfiles", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.EmployeeId }).IsUnique();
        builder.HasOne<HrmEmployee>().WithMany().HasForeignKey(row => row.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.SocialInsuranceCode).HasMaxLength(80);
        builder.Property(row => row.HealthCardNumber).HasMaxLength(80);
        builder.Property(row => row.MedicalFacility).HasMaxLength(160);
        builder.Property(row => row.Status).HasMaxLength(40);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
