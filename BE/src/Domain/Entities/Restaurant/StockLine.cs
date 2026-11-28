namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class StockLine : TenantEntity<Guid>
{
    public StockLine() => Id = Guid.NewGuid();

    public Guid StockDocumentId { get; set; }
    public Guid IngredientId { get; set; }
    public string IngredientName { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Delta { get; set; }
    public decimal BalanceAfter { get; set; }
}
