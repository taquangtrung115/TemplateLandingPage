namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Stock;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Stock;

public sealed class GetStockDocumentsQueryHandler(IRestaurantStore store) : IQueryHandler<GetStockDocumentsQuery, StockPage>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<StockPage>> Handle(GetStockDocumentsQuery request, CancellationToken cancellationToken) =>
        _store.GetStockDocumentsAsync(request.Kind, request.Page, request.IngredientId, cancellationToken);
}
