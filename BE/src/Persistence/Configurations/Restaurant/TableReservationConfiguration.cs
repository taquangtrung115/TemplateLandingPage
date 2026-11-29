namespace OnePortal.Persistence.Configurations.Restaurant;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Restaurant;

public sealed class TableReservationConfiguration : IEntityTypeConfiguration<TableReservation>
{
    public void Configure(EntityTypeBuilder<TableReservation> builder)
    {
        builder.ToTable("Reservations", "restaurant");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.RequestId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.StartsAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.DiningTableId, row.StartsAtUtc });
        builder.Property(row => row.Code).HasMaxLength(20);
        builder.Property(row => row.TrackingHash).HasMaxLength(64);
        builder.Property(row => row.Name).HasMaxLength(100);
        builder.Property(row => row.Phone).HasMaxLength(24);
        builder.Property(row => row.Note).HasMaxLength(400);
        builder.Property(row => row.IsWalkIn).HasDefaultValue(false);
        builder.HasOne<DiningTable>().WithMany().HasForeignKey(row => row.DiningTableId).OnDelete(DeleteBehavior.Restrict);
    }
}
