namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelGuide : TenantEntity<Guid>
{
    public TravelGuide() => Id = Guid.NewGuid();

    public string Name { get; set; } = "";
    public string Bio { get; set; } = "";
    public string Languages { get; set; } = "";
    public Guid[] TourIds { get; set; } = [];
    public bool IsActive { get; set; } = true;
}
