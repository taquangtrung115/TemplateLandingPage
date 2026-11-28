namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitStockReceiptItem : TenantEntity<Guid>
{
    public VfitStockReceiptItem() => Id = Guid.NewGuid();

    public Guid ReceiptId { get; set; }
    public Guid VariantSkuId { get; set; }
    public Guid ProductId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public decimal LineTotal { get; set; }
}
