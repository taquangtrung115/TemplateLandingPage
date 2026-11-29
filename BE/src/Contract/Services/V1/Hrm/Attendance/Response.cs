namespace OnePortal.Contract.Services.V1.Hrm.Attendance;

public sealed record ShiftView(Guid Id, string Code, string Name, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, int GraceMinutes, bool IsActive, int Revision);
public sealed record HolidayView(Guid Id, DateOnly HolidayDate, string Name, int Revision);
public sealed record PunchView(Guid Id, DateOnly WorkDate, DateTime PunchedAtUtc, string Direction, string Source, int? DistanceMeters);
public sealed record TimelineShiftView(DateOnly Date, string Code, TimeOnly StartTime, TimeOnly EndTime, TimeOnly? FirstIn, TimeOnly? LastOut, decimal OvertimeHours, string Status);
public sealed record TimelineEmployeeView(Guid Id, string Code, string Name, string Department, IReadOnlyList<TimelineShiftView> Shifts);
public sealed record TimelineView(DateOnly Start, DateOnly End, IReadOnlyList<TimelineEmployeeView> Employees, IReadOnlyList<HolidayView> Holidays);
public sealed record AttendancePeriodView(Guid Id, DateOnly StartDate, DateOnly EndDate, decimal StandardDays, string Status, int Revision);
public sealed record TimesheetView(Guid EmployeeId, string EmployeeCode, string EmployeeName, decimal PaidDays, decimal OvertimeHours, decimal UnpaidDays, DateTime? ConfirmedAtUtc);
public sealed record AttendanceDayView(Guid EmployeeId, string EmployeeCode, string EmployeeName, DateOnly WorkDate, string? ShiftCode, DateTime? FirstInUtc, DateTime? LastOutUtc, int PunchCount);
public sealed record SelfOverviewView(Guid EmployeeId, string Name, string EmployeeCode, string Branch, DateOnly Today, double? Latitude, double? Longitude, int Radius, string? Shift, TimeOnly? StartTime, TimeOnly? EndTime, decimal? LeaveRemaining, IReadOnlyList<PunchView> Punches, decimal? CompensatoryLeaveRemaining = null);
