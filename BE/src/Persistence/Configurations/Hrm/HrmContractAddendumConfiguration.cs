namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmContractAddendumConfiguration : IEntityTypeConfiguration<HrmContractAddendum>
{
    public void Configure(EntityTypeBuilder<HrmContractAddendum> builder)
    {
        builder.ToTable("ContractAddendums", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.AddendumNumber }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.ContractId, row.EffectiveFrom }).IsUnique();
        builder.HasOne<HrmLaborContract>().WithMany().HasForeignKey(row => row.ContractId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.AddendumNumber).HasMaxLength(80);
        builder.Property(row => row.BaseSalary).HasPrecision(18, 2);
        builder.Property(row => row.InsuranceSalary).HasPrecision(18, 2);
        builder.Property(row => row.Summary).HasMaxLength(1000);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
