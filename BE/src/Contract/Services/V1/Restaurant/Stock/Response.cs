namespace OnePortal.Contract.Services.V1.Restaurant.Stock;

public sealed record StockSummaryView(Guid Id, string Kind, string Reference, string Note, DateTime CreatedAtUtc, long Total, string? TableCode, Guid? ReversesId, bool IsReversed);
public sealed record StockLineView(Guid IngredientId, string Name, string Unit, decimal Delta, decimal BalanceAfter);
public sealed record SaleLineView(Guid MenuItemId, string Name, int Quantity, long UnitPrice);
public sealed record StockDocumentView(StockSummaryView Document, IReadOnlyList<StockLineView> StockLines, IReadOnlyList<SaleLineView> SaleLines);
public sealed record StockPage(IReadOnlyList<StockSummaryView> Items, bool HasMore);
