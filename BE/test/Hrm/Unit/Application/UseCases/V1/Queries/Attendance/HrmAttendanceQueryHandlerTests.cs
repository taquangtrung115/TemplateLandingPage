namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Attendance;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Attendance;
using OnePortal.Contract.Services.V1.Hrm.Attendance;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmAttendanceQueryHandlerTests
{
    [Fact]
    public Task GetSelfOverviewQueryPreservesStoreResult()
    {
        var request = new GetSelfOverviewQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, SelfOverviewView>(
            token => target => target.GetSelfOverviewAsync(token),
            (target, token) => new GetSelfOverviewQueryHandler(target).Handle(request, token),
            new SelfOverviewView(
                EmployeeId: Guid.NewGuid(),
                Name: "Sample record",
                EmployeeCode: "employee code sample",
                Branch: "branch sample",
                Today: new DateOnly(2027, 1, 9),
                Latitude: 6.5,
                Longitude: 7.5,
                Radius: 9,
                Shift: "shift sample",
                StartTime: new TimeOnly(17, 30),
                EndTime: new TimeOnly(18, 30),
                LeaveRemaining: 12.25m,
                Punches: [],
                CompensatoryLeaveRemaining: 14.25m));
    }

    [Fact]
    public Task GetTimelineQueryPreservesStoreResult()
    {
        var request = new GetTimelineQuery(
            Mode: "month",
            AnchorDate: new DateOnly(2027, 1, 6),
            DepartmentId: Guid.NewGuid(),
            BranchId: Guid.NewGuid(),
            ShiftId: Guid.NewGuid(),
            Self: true,
            Page: 8);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, TimelineView>(
            token => target => target.GetTimelineAsync(request.Mode, request.AnchorDate, request.DepartmentId, request.BranchId, request.ShiftId, request.Self, request.Page, token),
            (target, token) => new GetTimelineQueryHandler(target).Handle(request, token),
            new TimelineView(new DateOnly(2027, 1, 5), new DateOnly(2027, 1, 6), [], []));
    }

    [Fact]
    public Task GetTimesheetsQueryPreservesStoreResult()
    {
        var request = new GetTimesheetsQuery(Guid.NewGuid(), true, 4);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<TimesheetView>>(
            token => target => target.GetTimesheetsAsync(request.Id, request.Self, request.Page, token),
            (target, token) => new GetTimesheetsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListAttendanceDailyQueryPreservesStoreResult()
    {
        var request = new ListAttendanceDailyQuery(new DateOnly(2027, 1, 5), 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<AttendanceDayView>>(
            token => target => target.ListAttendanceDailyAsync(request.Date, request.Page, token),
            (target, token) => new ListAttendanceDailyQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListAttendancePeriodsQueryPreservesStoreResult()
    {
        var request = new ListAttendancePeriodsQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<AttendancePeriodView>>(
            token => target => target.ListAttendancePeriodsAsync(token),
            (target, token) => new ListAttendancePeriodsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListHolidaysQueryPreservesStoreResult()
    {
        var request = new ListHolidaysQuery(2027);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<HolidayView>>(
            token => target => target.ListHolidaysAsync(request.Year, token),
            (target, token) => new ListHolidaysQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListShiftsQueryPreservesStoreResult()
    {
        var request = new ListShiftsQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<ShiftView>>(
            token => target => target.ListShiftsAsync(token),
            (target, token) => new ListShiftsQueryHandler(target).Handle(request, token),
            []);
    }
}
