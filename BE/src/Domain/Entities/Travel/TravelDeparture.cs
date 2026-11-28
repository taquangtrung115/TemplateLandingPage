namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelDeparture : TenantEntity<Guid>
{
    public TravelDeparture() => Id = Guid.NewGuid();

    public Guid TourId { get; set; }
    public Guid? GuideId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public DateOnly LocalDate { get; set; }
    public int Capacity { get; set; }
    public bool IsOpen { get; set; } = true;
}
