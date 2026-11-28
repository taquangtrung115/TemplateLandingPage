namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class DiningTableConfiguration : IEntityTypeConfiguration<DiningTable>
{
    public void Configure(EntityTypeBuilder<DiningTable> builder)
    {
        builder.ToTable("DiningTables", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.Property(row => row.Code).HasMaxLength(24);
        builder.Property(row => row.Area).HasMaxLength(80);
    }
}
