namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmShiftDefinitionConfiguration : IEntityTypeConfiguration<HrmShiftDefinition>
{
    public void Configure(EntityTypeBuilder<HrmShiftDefinition> builder)
    {
        builder.ToTable("ShiftDefinitions", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
