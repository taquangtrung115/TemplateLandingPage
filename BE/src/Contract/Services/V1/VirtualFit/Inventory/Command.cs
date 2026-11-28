namespace OnePortal.Contract.Services.V1.VirtualFit.Inventory;

using OnePortal.Contract.Abstractions.Message;

public sealed record AdjustInventoryCommand(VfitAdjustmentInput Input) : ICommand<VfitInventorySkuView>;

public sealed record CreateReceiptCommand(VfitReceiptInput Input) : ICommand<VfitReceiptView>;

public sealed record SetReceiptStatusCommand(Guid Id, VfitReceiptStatusInput Input, bool Complete) : ICommand<VfitReceiptView>;

public sealed record VfitAdjustmentInput(Guid VariantSkuId, int DeltaQty, string? Note, int ExpectedRevision);
public sealed record VfitReceiptLineInput(Guid VariantSkuId, int Quantity, decimal UnitCost);
public sealed record VfitReceiptInput(string SupplierName, string? SupplierPhone, string? WarehouseLocation, string? Note, IReadOnlyList<VfitReceiptLineInput> Items);
public sealed record VfitReceiptStatusInput(int ExpectedRevision);
