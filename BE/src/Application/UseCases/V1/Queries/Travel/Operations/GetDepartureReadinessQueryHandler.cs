namespace OnePortal.Application.UseCases.V1.Queries.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class GetDepartureReadinessQueryHandler(ITravelStore store) : IQueryHandler<GetDepartureReadinessQuery, object>
{
    public Task<Result<object>> Handle(GetDepartureReadinessQuery request, CancellationToken ct) =>
        store.GetDepartureReadinessAsync(request.Days, request.Page, ct);
}
