namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class Ingredient : TenantEntity<Guid>
{
    public Ingredient() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal OnHand { get; set; }
    public decimal ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
}
