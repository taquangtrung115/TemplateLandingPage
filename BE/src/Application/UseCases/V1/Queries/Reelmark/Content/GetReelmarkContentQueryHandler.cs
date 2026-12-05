namespace OnePortal.Application.UseCases.V1.Queries.Reelmark.Content;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Reelmark.Content;

public sealed class GetReelmarkContentQueryHandler(IReelmarkStore store) : IQueryHandler<GetReelmarkContentQuery, ReelmarkContentView>
{
    private readonly IReelmarkStore _store = store;

    public Task<Result<ReelmarkContentView>> Handle(GetReelmarkContentQuery request, CancellationToken cancellationToken) =>
        _store.GetContentAsync(request.Admin, cancellationToken);
}
