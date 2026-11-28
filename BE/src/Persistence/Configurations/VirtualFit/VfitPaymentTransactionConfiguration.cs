namespace OnePortal.Persistence.Configurations.VirtualFit;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnePortal.Domain.Entities.VirtualFit;

public sealed class VfitPaymentTransactionConfiguration : IEntityTypeConfiguration<VfitPaymentTransaction>
{
    public void Configure(EntityTypeBuilder<VfitPaymentTransaction> builder)
    {
        builder.ToTable("PaymentTransactions", "vfit");
        builder.HasIndex(row => new { row.TenantId, row.TransactionCode }).IsUnique();
        builder.HasIndex(row => new { row.TenantId, row.Channel, row.ProviderTransId }).IsUnique().HasFilter("\"ProviderTransId\" IS NOT NULL AND \"Status\" <> 'Rejected'");
        builder.HasIndex(row => new { row.TenantId, row.OrderId }).IsUnique().HasFilter("\"Status\" IN ('PendingVerify', 'Verified')");
        builder.HasIndex(row => new { row.TenantId, row.Status, row.CreatedAtUtc });
        builder.HasIndex(row => new { row.TenantId, row.Channel, row.CreatedAtUtc });
        builder.HasOne<VfitOrder>().WithMany().HasForeignKey(row => row.OrderId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VfitBill>().WithMany().HasForeignKey(row => row.BillId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(row => row.TransactionCode).HasMaxLength(32);
        builder.Property(row => row.OrderCode).HasMaxLength(32);
        builder.Property(row => row.Amount).HasPrecision(18, 2);
        builder.Property(row => row.TransferMemo).HasMaxLength(25);
        builder.Property(row => row.ProviderTransId).HasMaxLength(80);
        builder.Property(row => row.CustomerPhone).HasMaxLength(20);
        builder.Property(row => row.Revision).IsConcurrencyToken();
    }
}
