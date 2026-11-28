namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class GetTimelineQueryHandler(IHrmStore store) : IQueryHandler<GetTimelineQuery, TimelineView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<TimelineView>> Handle(GetTimelineQuery request, CancellationToken cancellationToken) =>
        _store.GetTimelineAsync(request.Mode, request.AnchorDate, request.DepartmentId, request.BranchId, request.ShiftId, request.Self, request.Page, cancellationToken);
}
