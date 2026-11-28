namespace OnePortal.Application.UseCases.V1.Queries.Travel.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class TrackTravelTicketQueryHandler(ITravelStore store) : IQueryHandler<TrackTravelTicketQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(TrackTravelTicketQuery request, CancellationToken cancellationToken) =>
        _store.TrackTicketAsync(request.Input, cancellationToken);
}
