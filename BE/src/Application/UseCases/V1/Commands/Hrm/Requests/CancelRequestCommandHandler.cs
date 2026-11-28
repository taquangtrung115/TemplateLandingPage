namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class CancelRequestCommandHandler(IHrmStore store) : ICommandHandler<CancelRequestCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(CancelRequestCommand request, CancellationToken cancellationToken) =>
        _store.CancelRequestAsync(request.Id, request.Input, cancellationToken);
}
