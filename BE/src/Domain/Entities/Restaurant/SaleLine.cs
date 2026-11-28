namespace OnePortal.Domain.Entities.Restaurant;

using OnePortal.Domain.Abstractions;

public sealed class SaleLine : TenantEntity<Guid>
{
    public SaleLine() => Id = Guid.NewGuid();

    public Guid StockDocumentId { get; set; }
    public Guid MenuItemId { get; set; }
    public string MenuItemName { get; set; } = "";
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
}
