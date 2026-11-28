namespace OnePortal.Application.UseCases.V1.Commands.Travel.Bookings;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed class HoldBookingCommandHandler(ITravelStore store) : ICommandHandler<HoldBookingCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(HoldBookingCommand request, CancellationToken cancellationToken) =>
        _store.HoldAsync(request.Input, cancellationToken);
}
