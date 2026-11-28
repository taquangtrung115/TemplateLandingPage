namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Contracts;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Contracts;

public sealed class CreateAddendumCommandHandler(IHrmStore store) : ICommandHandler<CreateAddendumCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(CreateAddendumCommand request, CancellationToken cancellationToken) =>
        _store.CreateAddendumAsync(request.Id, request.Input, cancellationToken);
}
