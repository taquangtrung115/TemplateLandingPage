namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class MenuCategory : TenantEntity<Guid>
{
    public MenuCategory() => Id = Guid.NewGuid();

    public string Name { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
