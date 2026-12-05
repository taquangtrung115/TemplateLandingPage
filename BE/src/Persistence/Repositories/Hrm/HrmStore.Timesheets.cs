namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<AttendancePeriodView>>> ListAttendancePeriodsAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Employee)) return Denied<IReadOnlyList<AttendancePeriodView>>();
        var query = database.HrmAttendancePeriods.AsNoTracking();
        if (actor.Role != "Admin") query = query.Where(row => row.Status == "Locked"
            && database.HrmTimesheets.Any(sheet => sheet.PeriodId == row.Id && SelfEmployees().Any(employee => employee.Id == sheet.EmployeeId)));
        return Result.Success<IReadOnlyList<AttendancePeriodView>>(await query.OrderByDescending(row => row.StartDate).Take(120)
            .Select(row => new AttendancePeriodView(row.Id, row.StartDate, row.EndDate, row.StandardDays, row.Status, row.Revision)).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<TimesheetView>>> GetTimesheetsAsync(Guid id, bool self, int? page, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<TimesheetView>>();
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking();
        var query = from row in database.HrmTimesheets.AsNoTracking()
                    join employee in employees on row.EmployeeId equals employee.Id
                    join period in database.HrmAttendancePeriods.AsNoTracking() on row.PeriodId equals period.Id
                    where period.Id == id && (!self || period.Status == "Locked")
                    orderby employee.EmployeeCode, employee.Id
                    select new TimesheetView(row.EmployeeId, employee.EmployeeCode, employee.FullName, row.PaidDays,
                        row.OvertimeHours, row.UnpaidDays, row.ConfirmedAtUtc);
        return Result.Success<IReadOnlyList<TimesheetView>>(await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<AttendanceDayView>>> ListAttendanceDailyAsync(DateOnly? date, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<AttendanceDayView>>();
        var day = date ?? Today;
        if (!ValidDate(day)) return Invalid<IReadOnlyList<AttendanceDayView>>("Ngày không hợp lệ.");
        var employees = await database.HrmEmployees.AsNoTracking().Where(row => row.Status != "Terminated"
            || database.HrmPunches.Any(punch => punch.EmployeeId == row.Id && punch.WorkDate == day))
            .OrderBy(row => row.EmployeeCode).ThenBy(row => row.Id).Skip(Offset(page)).Take(Rows)
            .Select(row => new { row.Id, row.EmployeeCode, row.FullName }).ToListAsync(ct);
        var ids = employees.Select(row => row.Id).ToArray();
        var shifts = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                            join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                            where Enumerable.Contains(ids, assignment.EmployeeId) && assignment.WorkDate == day
                            select new { assignment.EmployeeId, shift.Code }).ToDictionaryAsync(row => row.EmployeeId, row => row.Code, ct);
        var punches = (await PunchSummaryAsync(day, day, ids, ct)).ToDictionary(row => row.EmployeeId);
        return Result.Success<IReadOnlyList<AttendanceDayView>>(employees.Select(employee =>
        {
            var punch = punches.GetValueOrDefault(employee.Id);
            return new AttendanceDayView(employee.Id, employee.EmployeeCode, employee.FullName, day, shifts.GetValueOrDefault(employee.Id),
                punch?.FirstInUtc, punch?.LastOutUtc, punch?.Count ?? 0);
        }).ToArray());
    }
    #endregion

    #region Period processing
    public Task<Result<Guid>> CreateAttendancePeriodAsync(AttendancePeriodInput input, CancellationToken ct) => WriteAsync(() =>
    {
        if (!ValidDate(input.StartDate) || input.StartDate.Day != 1 || input.StandardDays is <= 0 or > 31 || decimal.Round(input.StandardDays, 2) != input.StandardDays)
            return Task.FromResult(Invalid<Guid>("Chọn ngày đầu tháng và số ngày công chuẩn hợp lệ."));
        var period = new HrmAttendancePeriod { StartDate = input.StartDate, EndDate = input.StartDate.AddMonths(1).AddDays(-1), StandardDays = input.StandardDays };
        database.HrmAttendancePeriods.Add(period);
        return Task.FromResult(Result.Success(period.Id));
    }, ct);

    public Task<Result<int>> RecalculateAttendanceAsync(Guid id, RevisionInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var period = await database.HrmAttendancePeriods.SingleOrDefaultAsync(row => row.Id == id, ct);
        if (period is null) return Missing<int>();
        if (period.Revision != input.ExpectedRevision) return Stale<int>();
        if (period.Status != "Open") return Conflict<int>("Kỳ công đã chốt.");
        var count = await CalculateAttendanceAsync(period, ct);
        period.Revision++;
        return Result.Success(count);
    }, ct);

    public Task<Result<bool>> LockAttendanceAsync(Guid id, RevisionInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var period = await database.HrmAttendancePeriods.SingleOrDefaultAsync(row => row.Id == id, ct);
        if (period is null) return Missing<bool>();
        if (period.Revision != input.ExpectedRevision) return Stale<bool>();
        if (period.Status != "Open" || period.EndDate >= Today) return Conflict<bool>("Chỉ chốt kỳ công sau ngày cuối kỳ.");
        if (await database.HrmRequests.AsNoTracking().AnyAsync(row => row.Status == "Pending"
            && (row.Kind == "Leave" || row.Kind == "Trip" || row.Kind == "Overtime" || row.Kind == "Correction")
            && row.StartDate <= period.EndDate
            && (row.Kind == "Overtime" || row.Kind == "Correction" ? row.StartDate >= period.StartDate : row.EndDate >= period.StartDate), ct))
            return Conflict<bool>("Còn đơn ảnh hưởng bảng công đang chờ xử lý.");
        if (await CalculateAttendanceAsync(period, ct) == 0) return Conflict<bool>("Kỳ công chưa có phân ca cho nhân viên.");
        period.Status = "Locked";
        period.LockedAtUtc = Now;
        period.LockedByUserId = actor.UserId;
        period.Revision++;
        return Result.Success(true);
    }, ct);

    public Task<Result<bool>> ConfirmTimesheetAsync(Guid id, CancellationToken ct) => WriteAsync(async () =>
    {
        var employeeId = await SelfEmployeeIdAsync(ct);
        if (!employeeId.HasValue) return Missing<bool>();
        var sheet = await database.HrmTimesheets.SingleOrDefaultAsync(row => row.EmployeeId == employeeId && row.PeriodId == id
            && database.HrmAttendancePeriods.Any(period => period.Id == row.PeriodId && period.Status == "Locked"), ct);
        if (sheet is null) return Missing<bool>();
        sheet.ConfirmedAtUtc ??= Now;
        return Result.Success(true);
    }, ct, Access.Employee);

    private async Task<int> CalculateAttendanceAsync(HrmAttendancePeriod period, CancellationToken ct)
    {
        var shifts = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                            join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                            join employee in database.HrmEmployees.AsNoTracking() on assignment.EmployeeId equals employee.Id
                            where assignment.WorkDate >= period.StartDate && assignment.WorkDate <= period.EndDate
                                && assignment.WorkDate >= employee.HireDate && !employee.IsDemo
                            select new { assignment.EmployeeId, assignment.WorkDate, Shift = shift }).ToListAsync(ct);
        var ids = shifts.Select(row => row.EmployeeId).Distinct().ToArray();
        var holidays = (await database.HrmHolidays.AsNoTracking().Where(row => row.HolidayDate >= period.StartDate && row.HolidayDate <= period.EndDate)
            .Select(row => row.HolidayDate).ToListAsync(ct)).ToHashSet();
        var punches = (await PunchSummaryAsync(period.StartDate, period.EndDate, ids, ct)).ToDictionary(row => (row.EmployeeId, row.Date));
        var approved = (await database.HrmRequests.AsNoTracking().Where(row => row.Status == "Approved"
            && row.StartDate <= period.EndDate && (row.Kind == "Overtime" ? row.StartDate >= period.StartDate : row.EndDate >= period.StartDate)
            && Enumerable.Contains(ids, row.EmployeeId)
            && (row.Kind == "Leave" || row.Kind == "Trip" || row.Kind == "Overtime"))
            .Select(row => new { row.EmployeeId, row.Kind, row.StartDate, row.EndDate, row.Quantity }).ToListAsync(ct)).ToLookup(row => row.EmployeeId);
        var sheets = await database.HrmTimesheets.Where(row => row.PeriodId == period.Id).ToDictionaryAsync(row => row.EmployeeId, ct);

        foreach (var group in shifts.GroupBy(row => row.EmployeeId))
        {
            decimal paid = 0;
            foreach (var entry in group)
            {
                var day = entry.WorkDate;
                if (holidays.Contains(day) || approved[group.Key].Any(row => row.Kind != "Overtime" && row.StartDate <= day && row.EndDate >= day))
                { paid++; continue; }
                var punch = punches.GetValueOrDefault((group.Key, day));
                if (punch?.FirstInUtc is not DateTime first || punch.LastOutUtc is not DateTime last || last < first) continue;
                var (start, end) = HrmAttendanceCalculator.ShiftWindow(day, entry.Shift.StartTime, entry.Shift.EndTime);
                paid += HrmAttendanceCalculator.PaidDays(first + VietnamOffset, last + VietnamOffset, start, end,
                    entry.Shift.BreakMinutes, entry.Shift.GraceMinutes);
            }
            if (!sheets.Remove(group.Key, out var sheet))
            {
                sheet = new HrmTimesheet { PeriodId = period.Id, EmployeeId = group.Key };
                database.HrmTimesheets.Add(sheet);
            }
            sheet.PaidDays = Math.Min(paid, period.StandardDays);
            sheet.UnpaidDays = Math.Max(0, Math.Min(period.StandardDays, group.Count()) - sheet.PaidDays);
            sheet.OvertimeHours = approved[group.Key].Where(row => row.Kind == "Overtime").Sum(row => row.Quantity);
        }
        database.HrmTimesheets.RemoveRange(sheets.Values);
        return ids.Length;
    }
    #endregion
}
