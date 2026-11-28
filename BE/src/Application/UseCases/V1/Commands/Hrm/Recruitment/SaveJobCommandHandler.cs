namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed class SaveJobCommandHandler(IHrmStore store) : ICommandHandler<SaveJobCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(SaveJobCommand request, CancellationToken cancellationToken) =>
        _store.SaveJobAsync(request.Id, request.Input, cancellationToken);
}
