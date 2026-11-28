namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelPaymentConfiguration : IEntityTypeConfiguration<TravelPayment>
{
    public void Configure(EntityTypeBuilder<TravelPayment> builder)
    {
        builder.ToTable("Payments", "travel");
        builder.HasIndex(row => new { row.TenantId, row.BookingId }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.OrderNumber }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Provider, row.Reference }).IsUnique();
        builder.HasOne<TravelBooking>().WithMany().HasForeignKey(row => row.BookingId).OnDelete(DeleteBehavior.Restrict);
    }
}
