namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;

public sealed class GetIngredientsQueryHandler(IRestaurantStore store) : IQueryHandler<GetIngredientsQuery, IReadOnlyList<IngredientView>>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<IReadOnlyList<IngredientView>>> Handle(GetIngredientsQuery request, CancellationToken cancellationToken) =>
        _store.GetIngredientsAsync(cancellationToken);
}
