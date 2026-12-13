namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelBooking : TenantEntity<Guid>
{
    public TravelBooking() => Id = Guid.NewGuid();

    public Guid DepartureId { get; set; }
    public Guid GuideId { get; set; }
    public string Code { get; set; } = "";
    public string AccessHash { get; set; } = "";
    public string RequestHash { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Phone { get; set; } = "";
    public int Guests { get; set; }
    public long Amount { get; set; }
    public string Status { get; set; } = TravelStates.Held;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public string? CancellationReason { get; set; }
    public Guid? CancelledBy { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public long CancellationFee { get; set; }
    public string SnapshotJson { get; set; } = "{}";
}
