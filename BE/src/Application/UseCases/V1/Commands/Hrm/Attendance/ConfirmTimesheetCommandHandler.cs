namespace OnePortal.Application.UseCases.V1.Commands.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class ConfirmTimesheetCommandHandler(IHrmStore store) : ICommandHandler<ConfirmTimesheetCommand, bool>
{
    private readonly IHrmStore _store = store;

    public Task<Result<bool>> Handle(ConfirmTimesheetCommand request, CancellationToken cancellationToken) =>
        _store.ConfirmTimesheetAsync(request.Id, cancellationToken);
}
