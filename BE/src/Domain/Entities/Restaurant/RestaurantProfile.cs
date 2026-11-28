namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class RestaurantProfile : TenantEntity<Guid>
{
    public RestaurantProfile() => Id = Guid.NewGuid();

    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public string Phone { get; set; } = "";
    public int OpensAtMinute { get; set; } = 900;
    public int ClosesAtMinute { get; set; } = 1380;
    public int BookingMinutes { get; set; } = 90;
}
