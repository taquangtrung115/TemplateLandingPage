namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelPaymentReceipt : TenantEntity<Guid>
{
    public TravelPaymentReceipt() => Id = Guid.NewGuid();

    public Guid PaymentId { get; set; }
    public string Provider { get; set; } = "";
    public string Reference { get; set; } = "";
    public long Amount { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
}
