namespace OnePortal.Contract.Services.V1.Hrm.Attendance;

using OnePortal.Contract.Abstractions.Message;

public sealed record ShiftInput(string? Code, string? Name, TimeOnly StartTime, TimeOnly EndTime, int BreakMinutes, int GraceMinutes, bool IsActive, int ExpectedRevision);
public sealed record HolidayInput(DateOnly HolidayDate, string? Name, int ExpectedRevision);
public sealed record AssignShiftsInput(Guid ShiftId, IReadOnlyList<Guid>? EmployeeIds, DateOnly Start, DateOnly End, bool WeekdaysOnly);
public sealed record GpsPunchInput(Guid RequestId, string? Direction, double Latitude, double Longitude, double AccuracyMeters);
public sealed record ImportPunchRow(string? EmployeeCode, DateTimeOffset PunchedAt, string? Direction);
public sealed record ImportPunchesInput(IReadOnlyList<ImportPunchRow>? Rows);
public sealed record AttendancePeriodInput(DateOnly StartDate, decimal StandardDays);
public sealed record RevisionInput(int ExpectedRevision);

public sealed record SaveShiftCommand(Guid Id, ShiftInput Input) : ICommand<Guid>;
public sealed record SaveHolidayCommand(Guid Id, HolidayInput Input) : ICommand<Guid>;
public sealed record AssignShiftsCommand(AssignShiftsInput Input) : ICommand<int>;
public sealed record RecordGpsPunchCommand(GpsPunchInput Input) : ICommand<PunchView>;
public sealed record ImportPunchesCommand(ImportPunchesInput Input) : ICommand<int>;
public sealed record CreateAttendancePeriodCommand(AttendancePeriodInput Input) : ICommand<Guid>;
public sealed record RecalculateAttendanceCommand(Guid Id, RevisionInput Input) : ICommand<int>;
public sealed record LockAttendanceCommand(Guid Id, RevisionInput Input) : ICommand<bool>;
public sealed record ConfirmTimesheetCommand(Guid Id) : ICommand<bool>;
