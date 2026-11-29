namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class TableReservation : TenantEntity<Guid>
{
    public TableReservation() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public Guid RequestId { get; set; }
    public string TrackingHash { get; set; } = "";
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Note { get; set; } = "";
    public int Guests { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }
    public Guid? DiningTableId { get; set; }
    public ReservationStatus Status { get; set; }
    public bool IsDemo { get; set; }
    public bool IsWalkIn { get; set; }
}
