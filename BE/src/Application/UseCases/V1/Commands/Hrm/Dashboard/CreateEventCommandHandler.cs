namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Dashboard;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;

public sealed class CreateEventCommandHandler(IHrmStore store) : ICommandHandler<CreateEventCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(CreateEventCommand request, CancellationToken cancellationToken) =>
        _store.CreateEventAsync(request.Input, cancellationToken);
}
