namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelTicket : TenantEntity<Guid>
{
    public TravelTicket() => Id = Guid.NewGuid();

    public Guid? BookingId { get; set; }
    public string Code { get; set; } = "";
    public string AccessHash { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Message { get; set; } = "";
    public string Status { get; set; } = "Open";
    public string? Reply { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
