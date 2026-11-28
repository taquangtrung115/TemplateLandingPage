namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class GetSaleOptionsQueryHandler(IRestaurantStore store) : IQueryHandler<GetSaleOptionsQuery, SaleOptionsView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<SaleOptionsView>> Handle(GetSaleOptionsQuery request, CancellationToken cancellationToken) =>
        _store.GetSaleOptionsAsync(cancellationToken);
}
