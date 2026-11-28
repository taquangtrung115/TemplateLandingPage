namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class SaveDeclarationCommandHandler(IHrmStore store) : ICommandHandler<SaveDeclarationCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveDeclarationCommand request, CancellationToken cancellationToken) =>
        _store.SaveDeclarationAsync(request.Id, request.Input, cancellationToken);
}
