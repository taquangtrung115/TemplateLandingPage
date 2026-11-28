namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class SaveLeaveBalanceCommandHandler(IHrmStore store) : ICommandHandler<SaveLeaveBalanceCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(SaveLeaveBalanceCommand request, CancellationToken cancellationToken) =>
        _store.SaveLeaveBalanceAsync(request.Id, request.Input, cancellationToken);
}
