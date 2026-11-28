namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Stock;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Stock;

public sealed class GetStockDocumentQueryHandler(IRestaurantStore store) : IQueryHandler<GetStockDocumentQuery, StockDocumentView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<StockDocumentView>> Handle(GetStockDocumentQuery request, CancellationToken cancellationToken) =>
        _store.GetStockDocumentAsync(request.Id, cancellationToken);
}
