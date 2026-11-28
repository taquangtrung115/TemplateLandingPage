namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitInventoryLedger : TenantEntity<Guid>
{
    public VfitInventoryLedger() => Id = Guid.NewGuid();

    public Guid VariantSkuId { get; set; }
    public string SkuCode { get; set; } = string.Empty;
    public string MovementType { get; set; } = string.Empty;
    public int BeforeStockQty { get; set; }
    public int DeltaQty { get; set; }
    public int AfterStockQty { get; set; }
    public int BeforeReservedQty { get; set; }
    public int AfterReservedQty { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public string ReferenceCode { get; set; } = string.Empty;
    public string? Note { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
