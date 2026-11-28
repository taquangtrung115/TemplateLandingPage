namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelTicketConfiguration : IEntityTypeConfiguration<TravelTicket>
{
    public void Configure(EntityTypeBuilder<TravelTicket> builder)
    {
        builder.ToTable("Tickets", "travel");
        builder.HasIndex(row => new { row.TenantId, row.Code }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.AccessHash }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Status, row.CreatedAtUtc });
        builder.HasOne<TravelBooking>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.Restrict);
    }
}
