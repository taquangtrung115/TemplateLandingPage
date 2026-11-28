namespace OnePortal.Persistence.Configurations.Travel;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.Travel;

public sealed class TravelPaymentReceiptConfiguration : IEntityTypeConfiguration<TravelPaymentReceipt>
{
    public void Configure(EntityTypeBuilder<TravelPaymentReceipt> builder)
    {
        builder.ToTable("PaymentReceipts", "travel");
        builder.HasIndex(row => new { row.TenantId, row.Provider, row.Reference }).IsUnique();
        builder.HasOne<TravelPayment>().WithMany().HasForeignKey(row => row.PaymentId).OnDelete(DeleteBehavior.Restrict);
    }
}
