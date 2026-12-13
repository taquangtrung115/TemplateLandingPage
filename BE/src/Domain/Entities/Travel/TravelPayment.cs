namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelPayment : TenantEntity<Guid>
{
    public TravelPayment() => Id = Guid.NewGuid();

    public Guid BookingId { get; set; }
    public string Provider { get; set; } = "";
    public long OrderNumber { get; set; }
    public long ExpectedAmount { get; set; }
    public long? ReceivedAmount { get; set; }
    public long RefundedAmount { get; set; }
    public string Status { get; set; } = TravelStates.Pending;
    public string? CheckoutUrl { get; set; }
    public string? LinkId { get; set; }
    public string? Reference { get; set; }
    public DateTime? ReceivedAtUtc { get; set; }
    public string? ReviewNote { get; set; }
}
