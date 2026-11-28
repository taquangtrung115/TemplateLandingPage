namespace OnePortal.Contract.Services.V1.Hrm.Attendance;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetTimelineQuery(string? Mode, DateOnly? AnchorDate, Guid? DepartmentId, Guid? BranchId, Guid? ShiftId, bool Self, int? Page) : IQuery<TimelineView>;
public sealed record ListShiftsQuery() : IQuery<IReadOnlyList<ShiftView>>;
public sealed record ListHolidaysQuery(int? Year) : IQuery<IReadOnlyList<HolidayView>>;
public sealed record GetSelfOverviewQuery() : IQuery<SelfOverviewView>;
public sealed record ListAttendancePeriodsQuery() : IQuery<IReadOnlyList<AttendancePeriodView>>;
public sealed record GetTimesheetsQuery(Guid Id, bool Self, int? Page) : IQuery<IReadOnlyList<TimesheetView>>;
public sealed record ListAttendanceDailyQuery(DateOnly? Date, int? Page) : IQuery<IReadOnlyList<AttendanceDayView>>;
