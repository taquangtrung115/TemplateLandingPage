namespace OnePortal.Domain.Entities.VirtualFit;

using OnePortal.Domain.Abstractions;

public sealed class VfitStockReceipt : TenantEntity<Guid>
{
    public VfitStockReceipt() => Id = Guid.NewGuid();

    public string ReceiptCode { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string? SupplierPhone { get; set; }
    public string? WarehouseLocation { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "Draft";
    public int TotalQuantity { get; set; }
    public decimal TotalCost { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int Revision { get; set; } = 1;
    public List<VfitStockReceiptItem> Items { get; set; } = [];
}
