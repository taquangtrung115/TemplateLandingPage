namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class LockAttendanceCommandHandler(IHrmStore store) : ICommandHandler<LockAttendanceCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(LockAttendanceCommand request, CancellationToken cancellationToken) =>
        _store.LockAttendanceAsync(request.Id, request.Input, cancellationToken);
}
