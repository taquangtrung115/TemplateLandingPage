namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelSettings : TenantEntity<Guid>
{
    public TravelSettings() => Id = Guid.NewGuid();

    public string Brand { get; set; } = "";
    public string? ZaloUrl { get; set; }
    public string? FacebookUrl { get; set; }
    public string? MessengerUrl { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Hours { get; set; }
    public int GuideBufferMinutes { get; set; } = 60;
}
