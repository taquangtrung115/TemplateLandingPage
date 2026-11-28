namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class SaveDepartmentCommandHandler(IHrmStore store) : ICommandHandler<SaveDepartmentCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveDepartmentCommand request, CancellationToken cancellationToken) =>
        _store.SaveDepartmentAsync(request.Id, request.Input, cancellationToken);
}
