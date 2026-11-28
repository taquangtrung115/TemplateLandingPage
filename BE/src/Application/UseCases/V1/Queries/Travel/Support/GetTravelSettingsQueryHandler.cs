namespace OnePortal.Application.UseCases.V1.Queries.Travel.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class GetTravelSettingsQueryHandler(ITravelStore store) : IQueryHandler<GetTravelSettingsQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(GetTravelSettingsQuery request, CancellationToken cancellationToken) =>
        _store.GetSettingsAsync(cancellationToken);
}
