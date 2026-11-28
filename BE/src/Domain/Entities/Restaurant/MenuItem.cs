namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class MenuItem : TenantEntity<Guid>
{
    public MenuItem() => Id = Guid.NewGuid();

    public Guid CategoryId { get; set; }
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string ImagePath { get; set; } = "";
    public long Price { get; set; }
    public bool IsActive { get; set; } = true;
}
