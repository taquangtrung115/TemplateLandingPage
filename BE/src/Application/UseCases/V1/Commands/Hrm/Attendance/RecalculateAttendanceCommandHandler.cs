namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class RecalculateAttendanceCommandHandler(IHrmStore store) : ICommandHandler<RecalculateAttendanceCommand, int>
{
    private readonly IHrmStore _store = store;

    public Task<Result<int>> Handle(RecalculateAttendanceCommand request, CancellationToken cancellationToken) =>
        _store.RecalculateAttendanceAsync(request.Id, request.Input, cancellationToken);
}
