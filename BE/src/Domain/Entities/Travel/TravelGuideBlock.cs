namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelGuideBlock : TenantEntity<Guid>
{
    public TravelGuideBlock() => Id = Guid.NewGuid();

    public Guid GuideId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string Reason { get; set; } = "";
}
