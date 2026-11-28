namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class RecordGpsPunchCommandHandler(IHrmStore store) : ICommandHandler<RecordGpsPunchCommand, PunchView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<PunchView>> Handle(RecordGpsPunchCommand request, CancellationToken cancellationToken) =>
        _store.RecordGpsPunchAsync(request.Input, cancellationToken);
}
