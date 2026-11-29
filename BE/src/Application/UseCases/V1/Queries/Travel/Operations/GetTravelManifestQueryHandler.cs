namespace OnePortal.Application.UseCases.V1.Queries.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class GetTravelManifestQueryHandler(ITravelStore store) : IQueryHandler<GetTravelManifestQuery, object>
{
    public Task<Result<object>> Handle(GetTravelManifestQuery request, CancellationToken ct) =>
        store.GetManifestAsync(request.DepartureId, ct);
}
