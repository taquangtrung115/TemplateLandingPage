namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmBranchConfiguration : IEntityTypeConfiguration<HrmBranch>
{
    public void Configure(EntityTypeBuilder<HrmBranch> builder)
    {
        builder.ToTable("Branches", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Address).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
