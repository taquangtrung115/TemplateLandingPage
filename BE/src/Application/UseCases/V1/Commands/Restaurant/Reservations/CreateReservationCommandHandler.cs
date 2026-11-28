namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class CreateReservationCommandHandler(IRestaurantStore store) : ICommandHandler<CreateReservationCommand, GuestReservationView>
{
    private readonly IRestaurantStore _store = store;

    public Task<Result<GuestReservationView>> Handle(CreateReservationCommand request, CancellationToken cancellationToken) =>
        _store.CreateReservationAsync(request.Input, cancellationToken);
}
