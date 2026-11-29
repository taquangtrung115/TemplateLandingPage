namespace OnePortal.Application.UseCases.V1.Commands.Restaurant.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed class SeatWalkInCommandHandler(IRestaurantStore store) : ICommandHandler<SeatWalkInCommand, ReservationView>
{
    public Task<Result<ReservationView>> Handle(SeatWalkInCommand request, CancellationToken ct) => store.SeatWalkInAsync(request.Input, ct);
}
