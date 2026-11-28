namespace OnePortal.Application.UseCases.V1.Commands.Travel.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Support;

public sealed class ReplyTravelTicketCommandHandler(ITravelStore store) : ICommandHandler<ReplyTravelTicketCommand, object>
{
    private readonly ITravelStore _store = store;

    public Task<Result<object>> Handle(ReplyTravelTicketCommand request, CancellationToken cancellationToken) =>
        _store.ReplyTicketAsync(request.Id, request.Input, cancellationToken);
}
