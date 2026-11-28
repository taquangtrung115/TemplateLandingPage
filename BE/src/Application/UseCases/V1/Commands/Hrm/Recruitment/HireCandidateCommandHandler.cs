namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed class HireCandidateCommandHandler(IHrmStore store) : ICommandHandler<HireCandidateCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(HireCandidateCommand request, CancellationToken cancellationToken) =>
        _store.HireCandidateAsync(request.Id, request.Input, cancellationToken);
}
