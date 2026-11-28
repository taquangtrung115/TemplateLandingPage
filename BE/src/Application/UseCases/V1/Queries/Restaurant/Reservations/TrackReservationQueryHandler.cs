namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class TrackReservationQueryHandler(IRestaurantStore store) : IQueryHandler<TrackReservationQuery, GuestReservationView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<GuestReservationView>> Handle(TrackReservationQuery request, CancellationToken cancellationToken) =>
        _store.TrackReservationAsync(request.Input, cancellationToken);
}
