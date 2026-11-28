namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class ChangeReservationCommandHandler(IRestaurantStore store) : ICommandHandler<ChangeReservationCommand, ReservationView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<ReservationView>> Handle(ChangeReservationCommand request, CancellationToken cancellationToken) =>
        _store.ChangeReservationAsync(request.Id, request.Input, cancellationToken);
}
