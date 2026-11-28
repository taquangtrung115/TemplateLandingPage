namespace OnePortal.Application.UseCases.V1.Commands.Travel.Bookings;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed class CancelBookingCommandHandler(ITravelStore store) : ICommandHandler<CancelBookingCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(CancelBookingCommand request, CancellationToken cancellationToken) =>
        _store.CancelAsync(request.Input, cancellationToken);
}
