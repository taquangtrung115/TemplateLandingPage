namespace OnePortal.Contract.Services.V1.Restaurant.Stock;

using OnePortal.Contract.Abstractions.Message;

public sealed record StockEntry(Guid IngredientId, decimal Quantity);
public sealed record SaleEntry(Guid MenuItemId, int Quantity);
public sealed record PostStockInput(Guid RequestId, string? Kind, string? Reference, string? Note, IReadOnlyList<StockEntry>? Lines);
public sealed record PostSaleInput(Guid RequestId, Guid? DiningTableId, string? Note, IReadOnlyList<SaleEntry>? Lines);
public sealed record ReverseSaleInput(Guid RequestId, string? Note);

public sealed record PostStockCommand(PostStockInput Input) : ICommand<Guid>;
public sealed record PostSaleCommand(PostSaleInput Input) : ICommand<Guid>;
public sealed record ReverseSaleCommand(Guid Id, ReverseSaleInput Input) : ICommand<Guid>;
