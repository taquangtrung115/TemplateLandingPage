namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitProductVariantSku : TenantEntity<Guid>
{
    public VfitProductVariantSku() => Id = Guid.NewGuid();

    public Guid ProductId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;
    public string ColorName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = string.Empty;
    public int StockQty { get; set; }
    public int ReservedQty { get; set; }
    public int ReorderPoint { get; set; } = 5;
    public decimal AverageCost { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;

    public int AvailableQty => StockQty - ReservedQty;
}
