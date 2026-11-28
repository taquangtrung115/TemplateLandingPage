namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class RecipeLine : TenantEntity<Guid>
{
    public RecipeLine() => Id = Guid.NewGuid();

    public Guid MenuItemId { get; set; }
    public Guid IngredientId { get; set; }
    public decimal Quantity { get; set; }
}
