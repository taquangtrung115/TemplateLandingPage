namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitBillDetail : TenantEntity<Guid>
{
    public VfitBillDetail() => Id = Guid.NewGuid();

    public Guid BillId { get; set; }
    public Guid OrderItemId { get; set; }
    public Guid ProductId { get; set; }
    public Guid VariantSkuId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }
    public decimal TaxAmount { get; set; }
}
