namespace OnePortal.Contract.Services.V1.VirtualFit.Inventory;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetInventoryQuery(VfitInventoryFilter Filter) : IQuery<VfitPage<VfitInventorySkuView>>;

public sealed record GetLedgerQuery(VfitLedgerFilter Filter) : IQuery<VfitPage<VfitLedgerView>>;

public sealed record GetReceiptsQuery(VfitQueueFilter Filter) : IQuery<VfitPage<VfitReceiptView>>;

public sealed record VfitInventoryFilter(string? Search, string? CategorySlug, bool LowStockOnly, int Page, int PageSize, Guid? ProductId = null);
public sealed record VfitLedgerFilter(string? SkuCode, DateOnly? From, DateOnly? To, int Page, int PageSize);
