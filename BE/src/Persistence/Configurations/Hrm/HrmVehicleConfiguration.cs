namespace OnePortal.Persistence.Configurations.Hrm;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Hrm;

public sealed class HrmVehicleConfiguration : IEntityTypeConfiguration<HrmVehicle>
{
    public void Configure(EntityTypeBuilder<HrmVehicle> builder)
    {
        builder.ToTable("Vehicles", "hrm");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(80);
        builder.Property(row => row.Name).HasMaxLength(160);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
