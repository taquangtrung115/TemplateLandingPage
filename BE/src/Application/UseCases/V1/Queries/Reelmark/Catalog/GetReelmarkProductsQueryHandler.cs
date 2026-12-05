namespace OnePortal.Application.UseCases.V1.Queries.Reelmark.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Catalog;

public sealed class GetReelmarkProductsQueryHandler(IReelmarkStore store) : IQueryHandler<GetReelmarkProductsQuery, ReelmarkProductPage>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<ReelmarkProductPage>> Handle(GetReelmarkProductsQuery request, CancellationToken cancellationToken) =>
        _store.GetProductsAsync(request.Page, cancellationToken);
}
