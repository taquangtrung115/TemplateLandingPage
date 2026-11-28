namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitOrderItem : TenantEntity<Guid>
{
    public VfitOrderItem() => Id = Guid.NewGuid();

    public Guid OrderId { get; set; }
    public Guid ProductId { get; set; }
    public Guid VariantSkuId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;
    public string ThumbnailUrl { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}
