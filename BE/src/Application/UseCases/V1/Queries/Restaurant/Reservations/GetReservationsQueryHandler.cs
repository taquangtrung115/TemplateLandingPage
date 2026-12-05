namespace OnePortal.Application.UseCases.V1.Queries.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class GetReservationsQueryHandler(IRestaurantStore store) : IQueryHandler<GetReservationsQuery, ReservationPage>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<ReservationPage>> Handle(GetReservationsQuery request, CancellationToken cancellationToken) =>
        _store.GetReservationsAsync(request.Date, request.Status, request.Page, request.Search, cancellationToken);
}
