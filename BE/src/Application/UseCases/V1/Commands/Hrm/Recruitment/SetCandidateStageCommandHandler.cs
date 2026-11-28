namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed class SetCandidateStageCommandHandler(IHrmStore store) : ICommandHandler<SetCandidateStageCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(SetCandidateStageCommand request, CancellationToken cancellationToken) =>
        _store.SetCandidateStageAsync(request.Id, request.Input, cancellationToken);
}
