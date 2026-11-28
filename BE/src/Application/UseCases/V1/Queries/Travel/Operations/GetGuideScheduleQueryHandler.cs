namespace OnePortal.Application.UseCases.V1.Queries.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class GetGuideScheduleQueryHandler(ITravelStore store) : IQueryHandler<GetGuideScheduleQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(GetGuideScheduleQuery request, CancellationToken cancellationToken) =>
        _store.GetScheduleAsync(request.GuideId, request.From, request.To, cancellationToken);
}
