namespace OnePortal.Contract.Services.V1.VirtualFit.Inventory;

public sealed record VfitInventorySkuView(Guid Id, Guid ProductId, string SkuCode, string ProductName, string Size, string ColorName,
    string ColorHex, int StockQty, int ReservedQty, int AvailableQty, int ReorderPoint, decimal AverageCost, bool IsActive, int Revision);
public sealed record VfitLedgerView(Guid Id, Guid VariantSkuId, string SkuCode, string MovementType, int BeforeStockQty, int DeltaQty,
    int AfterStockQty, int BeforeReservedQty, int AfterReservedQty, string ReferenceType, string ReferenceCode, string? Note, DateTime CreatedAtUtc, Guid? CreatedByUserId);
public sealed record VfitReceiptLineView(Guid Id, Guid VariantSkuId, string SkuCode, string ProductName, string Size, string ColorName,
    int Quantity, decimal UnitCost, decimal LineTotal);
public sealed record VfitReceiptView(Guid Id, string ReceiptCode, string SupplierName, string? SupplierPhone, string? WarehouseLocation,
    string? Note, string Status, int TotalQuantity, decimal TotalCost, DateTime CreatedAtUtc, DateTime? CompletedAtUtc, int Revision,
    IReadOnlyList<VfitReceiptLineView> Items);
