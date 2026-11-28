namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class GetCatalogQueryHandler(IRestaurantStore store) : IQueryHandler<GetCatalogQuery, CatalogView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<CatalogView>> Handle(GetCatalogQuery request, CancellationToken cancellationToken) =>
        _store.GetCatalogAsync(cancellationToken);
}
