namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class SaveLeavePolicyCommandHandler(IHrmStore store) : ICommandHandler<SaveLeavePolicyCommand, bool>
{
    public Task<Result<bool>> Handle(SaveLeavePolicyCommand request, CancellationToken cancellationToken) =>
        store.SaveLeavePolicyAsync(request.Input, cancellationToken);
}
