namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class GetAvailableTablesQueryHandler(IRestaurantStore store) : IQueryHandler<GetAvailableTablesQuery, IReadOnlyList<TableView>>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<IReadOnlyList<TableView>>> Handle(GetAvailableTablesQuery request, CancellationToken cancellationToken) =>
        _store.GetAvailableTablesAsync(request.Id, cancellationToken);
}
