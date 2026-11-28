namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelDepartureConfiguration : IEntityTypeConfiguration<TravelDeparture>
{
    public void Configure(EntityTypeBuilder<TravelDeparture> builder)
    {
        builder.ToTable("Departures", "travel");
        builder.HasIndex(row => new { row.TenantId, row.TourId, row.StartsAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.TourId, row.LocalDate });
        builder.HasIndex(row => new { row.TenantId, row.GuideId, row.StartsAtUtc });
        builder.HasOne<TravelTour>().WithMany().HasForeignKey(row => row.TourId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TravelGuide>().WithMany().HasForeignKey(row => row.GuideId).OnDelete(DeleteBehavior.Restrict);
    }
}
