namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelBookingConfiguration : IEntityTypeConfiguration<TravelBooking>
{
    public void Configure(EntityTypeBuilder<TravelBooking> builder)
    {
        builder.ToTable("Bookings", "travel");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.AccessHash }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.DepartureId, row.Status, row.ExpiresAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.GuideId, row.Status });
        builder.HasOne<TravelDeparture>().WithMany().HasForeignKey(row => row.DepartureId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TravelGuide>().WithMany().HasForeignKey(row => row.GuideId).OnDelete(DeleteBehavior.Restrict);
    }
}
