namespace OnePortal.Application.UseCases.V1.Commands.Travel.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;

public sealed class CancelConfirmedBookingCommandHandler(ITravelStore store) : ICommandHandler<CancelConfirmedBookingCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(CancelConfirmedBookingCommand request, CancellationToken cancellationToken) =>
        _store.CancelConfirmedBookingAsync(request.Id, request.Input, cancellationToken);
}
