namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitOrderShipmentLog : TenantEntity<Guid>
{
    public VfitOrderShipmentLog() => Id = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public string? FromStatus { get; set; }
    public string ToStatus { get; set; } = string.Empty;
    public string? Carrier { get; set; }
    public string? TrackingNumber { get; set; }
    public string? LocationOrNote { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
