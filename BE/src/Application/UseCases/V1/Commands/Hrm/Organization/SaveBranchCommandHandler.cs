namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class SaveBranchCommandHandler(IHrmStore store) : ICommandHandler<SaveBranchCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveBranchCommand request, CancellationToken cancellationToken) =>
        _store.SaveBranchAsync(request.Id, request.Input, cancellationToken);
}
