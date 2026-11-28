namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed class ListAttendancePeriodsQueryHandler(IHrmStore store) : IQueryHandler<ListAttendancePeriodsQuery, IReadOnlyList<AttendancePeriodView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<AttendancePeriodView>>> Handle(ListAttendancePeriodsQuery request, CancellationToken cancellationToken) =>
        _store.ListAttendancePeriodsAsync(cancellationToken);
}
