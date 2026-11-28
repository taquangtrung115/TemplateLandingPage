namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class GetPublicMenuQueryHandler(IRestaurantStore store) : IQueryHandler<GetPublicMenuQuery, PublicMenuView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<PublicMenuView>> Handle(GetPublicMenuQuery request, CancellationToken cancellationToken) =>
        _store.GetPublicMenuAsync(cancellationToken);
}
