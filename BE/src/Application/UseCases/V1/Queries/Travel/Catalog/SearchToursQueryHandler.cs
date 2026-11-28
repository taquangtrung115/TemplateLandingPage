namespace OnePortal.Application.UseCases.V1.Queries.Travel.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Catalog;

public sealed class SearchToursQueryHandler(ITravelStore store) : IQueryHandler<SearchToursQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(SearchToursQuery request, CancellationToken cancellationToken) =>
        _store.SearchAsync(request, cancellationToken);
}
