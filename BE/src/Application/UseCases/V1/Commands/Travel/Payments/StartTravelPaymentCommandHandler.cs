namespace OnePortal.Application.UseCases.V1.Commands.Travel.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Payments;

public sealed class StartTravelPaymentCommandHandler(ITravelStore store) : ICommandHandler<StartTravelPaymentCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(StartTravelPaymentCommand request, CancellationToken cancellationToken) =>
        _store.StartPaymentAsync(request.Input, cancellationToken);
}
