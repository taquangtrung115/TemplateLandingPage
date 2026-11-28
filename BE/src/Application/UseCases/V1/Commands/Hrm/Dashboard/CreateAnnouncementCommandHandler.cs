namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Dashboard;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;

public sealed class CreateAnnouncementCommandHandler(IHrmStore store) : ICommandHandler<CreateAnnouncementCommand, Guid>
{
    private readonly IHrmStore _store = store;

    public Task<Result<Guid>> Handle(CreateAnnouncementCommand request, CancellationToken cancellationToken) =>
        _store.CreateAnnouncementAsync(request.Input, cancellationToken);
}
