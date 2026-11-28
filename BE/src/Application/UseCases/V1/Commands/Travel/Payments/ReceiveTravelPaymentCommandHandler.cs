namespace OnePortal.Application.UseCases.V1.Commands.Travel.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Payments;

public sealed class ReceiveTravelPaymentCommandHandler(ITravelStore store) : ICommandHandler<ReceiveTravelPaymentCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(ReceiveTravelPaymentCommand request, CancellationToken cancellationToken) =>
        _store.ReceivePaymentAsync(request.Provider, request.Payload, cancellationToken);
}
