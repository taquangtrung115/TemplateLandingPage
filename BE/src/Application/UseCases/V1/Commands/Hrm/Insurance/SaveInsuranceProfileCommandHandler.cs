namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class SaveInsuranceProfileCommandHandler(IHrmStore store) : ICommandHandler<SaveInsuranceProfileCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(SaveInsuranceProfileCommand request, CancellationToken cancellationToken) =>
        _store.SaveInsuranceProfileAsync(request.Id, request.Input, cancellationToken);
}
