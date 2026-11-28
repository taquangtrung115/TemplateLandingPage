namespace OnePortal.Application.UseCases.V1.Commands.Travel.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class CreateTravelTicketCommandHandler(ITravelStore store) : ICommandHandler<CreateTravelTicketCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(CreateTravelTicketCommand request, CancellationToken cancellationToken) =>
        _store.CreateTicketAsync(request.Input, cancellationToken);
}
