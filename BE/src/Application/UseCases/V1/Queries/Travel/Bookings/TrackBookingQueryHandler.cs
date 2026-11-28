namespace OnePortal.Application.UseCases.V1.Queries.Travel.Bookings;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed class TrackBookingQueryHandler(ITravelStore store) : IQueryHandler<TrackBookingQuery, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(TrackBookingQuery request, CancellationToken cancellationToken) =>
        _store.TrackAsync(request.Input, cancellationToken);
}
