namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ReassignApprovalCommandHandler(IHrmStore store) : ICommandHandler<ReassignApprovalCommand, bool>
{
    public Task<Result<bool>> Handle(ReassignApprovalCommand request, CancellationToken cancellationToken) =>
        store.ReassignApprovalAsync(request.Id, request.Input, cancellationToken);
}
