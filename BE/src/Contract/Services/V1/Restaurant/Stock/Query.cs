namespace OnePortal.Contract.Services.V1.Restaurant.Stock;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetStockDocumentsQuery(string? Kind, int Page, Guid? IngredientId) : IQuery<StockPage>;
public sealed record GetStockDocumentQuery(Guid Id) : IQuery<StockDocumentView>;
