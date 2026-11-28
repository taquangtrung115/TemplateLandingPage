namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed class SaveCycleCommandHandler(IHrmStore store) : ICommandHandler<SaveCycleCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveCycleCommand request, CancellationToken cancellationToken) =>
        _store.SaveCycleAsync(request.Id, request.Input, cancellationToken);
}
