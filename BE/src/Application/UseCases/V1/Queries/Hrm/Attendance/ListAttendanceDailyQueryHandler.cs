namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class ListAttendanceDailyQueryHandler(IHrmStore store) : IQueryHandler<ListAttendanceDailyQuery, IReadOnlyList<AttendanceDayView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<AttendanceDayView>>> Handle(ListAttendanceDailyQuery request, CancellationToken cancellationToken) =>
        _store.ListAttendanceDailyAsync(request.Date, request.Page, cancellationToken);
}
