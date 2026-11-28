namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class DiningTable : TenantEntity<Guid>
{
    public DiningTable() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Area { get; set; } = "";
    public int Seats { get; set; }
    public bool IsActive { get; set; } = true;
}
