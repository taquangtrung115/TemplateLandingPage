namespace OnePortal.Application.UseCases.V1.Queries.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class GetTravelOperationsQueryHandler(ITravelStore store) : IQueryHandler<GetTravelOperationsQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(GetTravelOperationsQuery request, CancellationToken cancellationToken) =>
        _store.GetOperationsAsync(request.Section, request.Page, request.IncludePageInfo, cancellationToken);
}
