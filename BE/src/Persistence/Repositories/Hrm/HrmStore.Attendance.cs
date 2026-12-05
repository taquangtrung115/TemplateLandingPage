namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Attendance;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Schedule and self service
    public async Task<Result<TimelineView>> GetTimelineAsync(string? mode, DateOnly? anchorDate, Guid? departmentId, Guid? branchId,
        Guid? shiftId, bool self, int? page, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<TimelineView>();
        var anchor = anchorDate ?? Today;
        if (!ValidDate(anchor) || mode is not (null or "day" or "week" or "month" or "year"))
            return Invalid<TimelineView>("Chọn ngày và góc nhìn hợp lệ.");

        var start = mode switch
        {
            "week" => anchor.AddDays(-((int)anchor.DayOfWeek + 6) % 7),
            "month" => new DateOnly(anchor.Year, anchor.Month, 1),
            "year" => new DateOnly(anchor.Year, 1, 1),
            _ => anchor
        };
        var end = mode switch { "week" => start.AddDays(6), "month" => start.AddMonths(1).AddDays(-1), "year" => start.AddYears(1).AddDays(-1), _ => start };
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking().Where(row => row.Status != "Terminated");
        if (departmentId.HasValue) employees = employees.Where(row => row.DepartmentId == departmentId);
        if (branchId.HasValue) employees = employees.Where(row => row.BranchId == branchId);
        if (shiftId.HasValue) employees = employees.Where(row => database.HrmShiftAssignments.Any(shift =>
            shift.EmployeeId == row.Id && shift.ShiftId == shiftId && shift.WorkDate >= start && shift.WorkDate <= end));

        var selected = await (from employee in employees
                              join department in database.HrmDepartments.AsNoTracking() on employee.DepartmentId equals department.Id
                              orderby employee.EmployeeCode, employee.Id
                              select new { employee.Id, employee.EmployeeCode, employee.FullName, Department = department.Name })
            .Skip(Offset(page, 25)).Take(25).ToListAsync(ct);
        if (self && selected.Count == 0) return Missing<TimelineView>("Tài khoản chưa được liên kết với hồ sơ nhân viên.");
        var ids = selected.Select(row => row.Id).ToArray();
        var assigned = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                              join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                              where Enumerable.Contains(ids, assignment.EmployeeId) && assignment.WorkDate >= start && assignment.WorkDate <= end
                              where !shiftId.HasValue || shift.Id == shiftId
                              orderby assignment.WorkDate
                              select new { assignment.EmployeeId, assignment.WorkDate, Shift = shift }).ToListAsync(ct);
        var punches = await PunchSummaryAsync(start, end, ids, ct);
        var requests = await database.HrmRequests.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId) && row.Status == "Approved"
            && (row.Kind == "Leave" || row.Kind == "Trip" || row.Kind == "Overtime") && row.StartDate <= end
            && (row.Kind == "Overtime" ? row.StartDate >= start : row.EndDate >= start))
            .Select(row => new { row.EmployeeId, row.Kind, row.StartDate, row.EndDate, row.Quantity }).ToListAsync(ct);
        var holidays = await database.HrmHolidays.AsNoTracking().Where(row => row.HolidayDate >= start && row.HolidayDate <= end)
            .OrderBy(row => row.HolidayDate).Select(row => new HolidayView(row.Id, row.HolidayDate, row.Name, row.Revision)).ToListAsync(ct);
        var shiftsByEmployee = assigned.ToLookup(row => row.EmployeeId);
        var requestsByEmployee = requests.ToLookup(row => row.EmployeeId);
        var punchesByDate = punches.ToDictionary(row => (row.EmployeeId, row.Date));
        var holidayDates = holidays.Select(row => row.HolidayDate).ToHashSet();

        var data = selected.Select(employee =>
        {
            var employeeShifts = shiftsByEmployee[employee.Id].ToDictionary(row => row.WorkDate);
            var employeeRequests = requestsByEmployee[employee.Id].ToArray();
            var dates = employeeShifts.Keys.Union(punches.Where(row => row.EmployeeId == employee.Id).Select(row => row.Date))
                .Union(employeeRequests.Where(row => row.Kind != "Overtime").SelectMany(row =>
                {
                    var from = row.StartDate < start ? start : row.StartDate;
                    var until = row.EndDate > end ? end : row.EndDate;
                    return Enumerable.Range(0, until.DayNumber - from.DayNumber + 1).Select(from.AddDays);
                })).Union(employeeRequests.Where(row => row.Kind == "Overtime").Select(row => row.StartDate)).Order().ToArray();

            return new TimelineEmployeeView(employee.Id, employee.EmployeeCode, employee.FullName, employee.Department, dates.Select(day =>
            {
                var shift = employeeShifts.GetValueOrDefault(day)?.Shift;
                var punch = punchesByDate.GetValueOrDefault((employee.Id, day));
                var entries = employeeRequests.Where(row => row.Kind == "Overtime" ? row.StartDate == day : row.StartDate <= day && row.EndDate >= day).ToArray();
                var status = entries.Any(row => row.Kind == "Leave") ? "Leave" : entries.Any(row => row.Kind == "Trip") ? "Trip"
                    : holidayDates.Contains(day) ? "Holiday" : punch?.FirstInUtc is not null ? "Present" : "Scheduled";
                return new TimelineShiftView(day, shift?.Code ?? "", shift?.StartTime ?? default, shift?.EndTime ?? default,
                    LocalTime(punch?.FirstInUtc), LocalTime(punch?.LastOutUtc), entries.Where(row => row.Kind == "Overtime").Sum(row => row.Quantity), status);
            }).ToArray());
        }).ToArray();
        return Result.Success(new TimelineView(start, end, data, holidays));
    }

    public async Task<Result<SelfOverviewView>> GetSelfOverviewAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Employee)) return Denied<SelfOverviewView>();
        var employee = await (from row in SelfEmployees()
                              join location in database.HrmBranches.AsNoTracking() on row.BranchId equals location.Id
                              select new { row.Id, row.FullName, row.EmployeeCode, Branch = location }).SingleOrDefaultAsync(ct);
        if (employee is null) return Missing<SelfOverviewView>("Tài khoản chưa được liên kết với hồ sơ nhân viên.");

        var now = Now;
        var day = await ResolveWorkDateAsync(employee.Id, now, ct);
        var shift = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                           join definition in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals definition.Id
                           where assignment.EmployeeId == employee.Id && assignment.WorkDate == day
                           select new { definition.Code, definition.StartTime, definition.EndTime }).SingleOrDefaultAsync(ct);
        var leaveYear = LeaveYear(day, await ReadLeavePolicyAsync(ct));
        var balance = await database.HrmLeaveBalances.AsNoTracking().Where(row => row.EmployeeId == employee.Id && row.Year == leaveYear)
            .Select(row => new { Annual = row.EntitledDays - row.UsedDays,
                Compensatory = row.CompensatoryEntitledDays - row.CompensatoryUsedDays }).SingleOrDefaultAsync(ct);
        var punches = await database.HrmPunches.AsNoTracking().Where(row => row.EmployeeId == employee.Id && row.WorkDate == day)
            .OrderByDescending(row => row.PunchedAtUtc).ThenBy(row => row.Id).Take(40).Select(row =>
                new PunchView(row.Id, row.WorkDate, row.PunchedAtUtc, row.Direction, row.Source, row.DistanceMeters)).ToListAsync(ct);
        var branch = employee.Branch;
        return Result.Success(new SelfOverviewView(employee.Id, employee.FullName, employee.EmployeeCode, branch.Name, day,
            branch.IsActive ? branch.Latitude : null, branch.IsActive ? branch.Longitude : null, branch.GeofenceRadiusMeters,
            shift?.Code, shift?.StartTime, shift?.EndTime, balance?.Annual, punches, balance?.Compensatory));
    }

    public async Task<Result<IReadOnlyList<ShiftView>>> ListShiftsAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<ShiftView>>();
        return Result.Success<IReadOnlyList<ShiftView>>(await database.HrmShiftDefinitions.AsNoTracking().OrderBy(row => row.Code).Take(250)
            .Select(row => new ShiftView(row.Id, row.Code, row.Name, row.StartTime, row.EndTime, row.BreakMinutes, row.GraceMinutes, row.IsActive, row.Revision)).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<HolidayView>>> ListHolidaysAsync(int? year, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<HolidayView>>();
        var target = Math.Clamp(year ?? Today.Year, 1900, 2100);
        var start = new DateOnly(target, 1, 1);
        var end = start.AddYears(1);
        return Result.Success<IReadOnlyList<HolidayView>>(await database.HrmHolidays.AsNoTracking()
            .Where(row => row.HolidayDate >= start && row.HolidayDate < end).OrderBy(row => row.HolidayDate)
            .Select(row => new HolidayView(row.Id, row.HolidayDate, row.Name, row.Revision)).ToListAsync(ct));
    }
    #endregion

    #region Shifts and punches
    public Task<Result<Guid>> SaveShiftAsync(Guid id, ShiftInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var length = (input.EndTime - input.StartTime).TotalMinutes;
        if (!Required(input.Code, 80) || !Required(input.Name, 160) || length is <= 0 or > 16 * 60
            || input.BreakMinutes < 0 || input.BreakMinutes >= length || input.GraceMinutes is < 0 or > 60)
            return Invalid<Guid>("Kiểm tra mã ca, giờ làm, giờ nghỉ và thời gian ân hạn.");
        var row = id == Guid.Empty ? new HrmShiftDefinition() : await database.HrmShiftDefinitions.SingleOrDefaultAsync(shift => shift.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        if (id != Guid.Empty && (row.StartTime != input.StartTime || row.EndTime != input.EndTime || row.BreakMinutes != input.BreakMinutes
            || row.GraceMinutes != input.GraceMinutes || row.Code != Clean(input.Code).ToUpperInvariant())
            && await database.HrmShiftAssignments.AsNoTracking().AnyAsync(assignment => assignment.ShiftId == id, ct))
            return Conflict<Guid>("Ca đã được phân công. Tạo mã ca mới để đổi giờ hoặc quy tắc công.");
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.StartTime = input.StartTime;
        row.EndTime = input.EndTime;
        row.BreakMinutes = input.BreakMinutes;
        row.GraceMinutes = input.GraceMinutes;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmShiftDefinitions.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<Guid>> SaveHolidayAsync(Guid id, HolidayInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Name, 160) || !ValidDate(input.HolidayDate)) return Invalid<Guid>("Nhập ngày và tên ngày nghỉ.");
        var row = id == Guid.Empty ? new HrmHoliday() : await database.HrmHolidays.SingleOrDefaultAsync(holiday => holiday.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        var previousDate = id == Guid.Empty ? input.HolidayDate : row.HolidayDate;
        if (await IsLockedAsync(previousDate, previousDate, ct) || previousDate != input.HolidayDate && await IsLockedAsync(input.HolidayDate, input.HolidayDate, ct))
            return Conflict<Guid>("Kỳ công của ngày nghỉ đã chốt.");
        row.HolidayDate = input.HolidayDate;
        row.Name = Clean(input.Name);
        if (id == Guid.Empty) database.HrmHolidays.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<int>> AssignShiftsAsync(AssignShiftsInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.EmployeeIds is not { Count: > 0 and <= 100 } || !ValidDate(input.Start) || !ValidDate(input.End)
            || input.End < input.Start || input.End.DayNumber - input.Start.DayNumber > 62)
            return Invalid<int>("Chọn tối đa 100 nhân viên và khoảng thời gian tối đa 63 ngày.");
        var ids = input.EmployeeIds.Distinct().ToArray();
        if (!await database.HrmShiftDefinitions.AsNoTracking().AnyAsync(row => row.Id == input.ShiftId && row.IsActive, ct)
            || await database.HrmEmployees.AsNoTracking().CountAsync(row => Enumerable.Contains(ids, row.Id) && row.Status != "Terminated" && !row.IsDemo, ct) != ids.Length)
            return Invalid<int>("Ca hoặc nhân viên không hợp lệ.");
        if (await IsLockedAsync(input.Start, input.End, ct)) return Conflict<int>("Khoảng ngày có kỳ công đã chốt.");
        var existing = await database.HrmShiftAssignments.Where(row => Enumerable.Contains(ids, row.EmployeeId)
            && row.WorkDate >= input.Start && row.WorkDate <= input.End).ToDictionaryAsync(row => (row.EmployeeId, row.WorkDate), ct);

        var changes = 0;
        for (var day = input.Start; day <= input.End; day = day.AddDays(1))
        {
            if (input.WeekdaysOnly && day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            foreach (var employeeId in ids)
            {
                if (existing.TryGetValue((employeeId, day), out var row))
                {
                    if (row.ShiftId == input.ShiftId) continue;
                    row.ShiftId = input.ShiftId;
                    row.Revision++;
                }
                else database.HrmShiftAssignments.Add(new HrmShiftAssignment { EmployeeId = employeeId, ShiftId = input.ShiftId, WorkDate = day });
                changes++;
            }
        }
        return Result.Success(changes);
    }, ct);

    public Task<Result<PunchView>> RecordGpsPunchAsync(GpsPunchInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.RequestId == Guid.Empty || input.Direction is not ("In" or "Out") || !Coordinates(input.Latitude, input.Longitude)
            || !double.IsFinite(input.AccuracyMeters) || input.AccuracyMeters <= 0)
            return Invalid<PunchView>("Thiếu vị trí GPS hoặc thông tin chấm công hợp lệ.");
        var employee = await (from row in SelfEmployees()
                              join location in database.HrmBranches.AsNoTracking() on row.BranchId equals location.Id
                              select new { row.Id, Branch = location }).SingleOrDefaultAsync(ct);
        if (employee is null) return Missing<PunchView>("Tài khoản chưa được liên kết với hồ sơ nhân viên.");
        var existing = await database.HrmPunches.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == input.RequestId, ct);
        if (existing is not null)
            return existing.EmployeeId == employee.Id && existing.Direction == input.Direction
                ? Result.Success(ToPunchView(existing)) : Conflict<PunchView>("Mã yêu cầu đã được sử dụng.");

        var branch = employee.Branch;
        if (!branch.IsActive || branch.Latitude is not double latitude || branch.Longitude is not double longitude)
            return Invalid<PunchView>("Chi nhánh chưa cấu hình điểm chấm công GPS.");
        var distance = HrmAttendanceCalculator.DistanceMeters(input.Latitude, input.Longitude, latitude, longitude);
        if (input.AccuracyMeters > Math.Min(branch.GeofenceRadiusMeters / 2d, 100))
            return Invalid<PunchView>("Định vị chưa đủ chính xác. Hãy thử lại ở vị trí thoáng hơn.");
        if (distance + input.AccuracyMeters > branch.GeofenceRadiusMeters)
            return Invalid<PunchView>("Vị trí chưa nằm chắc chắn trong vùng chấm công.");

        var now = Now;
        var date = await ResolveWorkDateAsync(employee.Id, now, ct);
        if (await IsLockedAsync(date, date, ct)) return Conflict<PunchView>("Kỳ công đã chốt.");
        var latest = await database.HrmPunches.AsNoTracking().Where(row => row.EmployeeId == employee.Id && row.WorkDate == date)
            .OrderByDescending(row => row.PunchedAtUtc).ThenByDescending(row => row.Id).Select(row => row.Direction).FirstOrDefaultAsync(ct);
        if (latest == input.Direction || latest is null && input.Direction == "Out")
            return Conflict<PunchView>("Lượt chấm công phải theo thứ tự vào ca, tan ca.");

        // Keep the decision and distance for audit without retaining precise employee coordinates.
        var punch = new HrmPunch { EmployeeId = employee.Id, BranchId = branch.Id, RequestId = input.RequestId, Direction = input.Direction,
            WorkDate = date, PunchedAtUtc = now, DistanceMeters = (int)Math.Round(distance), RecordedByUserId = actor.UserId!.Value };
        database.HrmPunches.Add(punch);
        return Result.Success(ToPunchView(punch));
    }, ct, Access.Employee);

    public Task<Result<int>> ImportPunchesAsync(ImportPunchesInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var now = Now;
        if (input.Rows is not { Count: > 0 and <= 500 } || input.Rows.Any(row => row is null || !Required(row.EmployeeCode, 80)
            || row.Direction is not ("In" or "Out") || row.PunchedAt.UtcDateTime < now.AddYears(-2) || row.PunchedAt.UtcDateTime > now))
            return Invalid<int>("Nhập tối đa 500 lượt hợp lệ trong hai năm qua, gồm mã nhân viên, mốc giờ có múi giờ và chiều vào/ra.");

        var codes = input.Rows.Select(row => Clean(row.EmployeeCode).ToUpperInvariant()).Distinct().ToArray();
        var employees = await database.HrmEmployees.AsNoTracking().Where(row => Enumerable.Contains(codes, row.EmployeeCode) && !row.IsDemo)
            .Select(row => new { row.Id, row.EmployeeCode, row.BranchId }).ToDictionaryAsync(row => row.EmployeeCode, ct);
        if (employees.Count != codes.Length) return Invalid<int>("Có mã nhân viên không thuộc workspace.");
        var first = input.Rows.Min(row => row.PunchedAt.UtcDateTime);
        var last = input.Rows.Max(row => row.PunchedAt.UtcDateTime);
        var firstDate = DateOnly.FromDateTime(first + VietnamOffset).AddDays(-1);
        var lastDate = DateOnly.FromDateTime(last + VietnamOffset);
        var ids = employees.Values.Select(row => row.Id).ToArray();
        var locked = await database.HrmAttendancePeriods.AsNoTracking().Where(row => row.Status == "Locked" && row.StartDate <= lastDate && row.EndDate >= firstDate)
            .Select(row => new { row.StartDate, row.EndDate }).ToListAsync(ct);
        var nights = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                            join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                            where Enumerable.Contains(ids, assignment.EmployeeId) && assignment.WorkDate >= firstDate && assignment.WorkDate < lastDate
                                && shift.EndTime < shift.StartTime
                            select new { assignment.EmployeeId, assignment.WorkDate, shift.EndTime })
            .ToDictionaryAsync(row => (row.EmployeeId, row.WorkDate), ct);
        var existing = (await database.HrmPunches.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId)
            && row.PunchedAtUtc >= first && row.PunchedAtUtc <= last)
            .Select(row => new { row.EmployeeId, row.PunchedAtUtc, row.Direction }).ToListAsync(ct))
            .Select(row => (row.EmployeeId, row.PunchedAtUtc, row.Direction)).ToHashSet();

        var imported = 0;
        foreach (var row in input.Rows)
        {
            var employee = employees[Clean(row.EmployeeCode).ToUpperInvariant()];
            var instant = row.PunchedAt.UtcDateTime;
            var local = instant + VietnamOffset;
            var date = DateOnly.FromDateTime(local);
            var previous = date.AddDays(-1);
            if (nights.TryGetValue((employee.Id, previous), out var night) && local <= date.ToDateTime(night.EndTime).AddHours(3)) date = previous;
            if (!existing.Add((employee.Id, instant, row.Direction!))) continue;
            if (locked.Any(period => period.StartDate <= date && period.EndDate >= date))
                return Conflict<int>("Tệp có lượt chấm công mới thuộc kỳ đã chốt.");
            database.HrmPunches.Add(new HrmPunch { EmployeeId = employee.Id, BranchId = employee.BranchId, WorkDate = date,
                PunchedAtUtc = instant, Direction = row.Direction!, Source = "CardImport", RequestId = Guid.NewGuid(), RecordedByUserId = actor.UserId!.Value });
            imported++;
        }
        return Result.Success(imported);
    }, ct);
    #endregion

    #region Attendance query helpers
    private const string CorrectionOverrideSource = "CorrectionOverride";

    private async Task<DateOnly> ResolveWorkDateAsync(Guid id, DateTime timestamp, CancellationToken ct)
    {
        var local = timestamp + VietnamOffset;
        var date = DateOnly.FromDateTime(local);
        var previous = date.AddDays(-1);
        var overnightEnd = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                                  join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                                  where assignment.EmployeeId == id && assignment.WorkDate == previous && shift.EndTime < shift.StartTime
                                  select (TimeOnly?)shift.EndTime).SingleOrDefaultAsync(ct);
        return overnightEnd.HasValue && local <= date.ToDateTime(overnightEnd.Value).AddHours(3) ? previous : date;
    }

    private Task<bool> IsLockedAsync(DateOnly start, DateOnly end, CancellationToken ct) =>
        database.HrmAttendancePeriods.AsNoTracking().AnyAsync(row => row.Status == "Locked" && row.StartDate <= end && row.EndDate >= start, ct);

    private sealed record PunchSummary(Guid EmployeeId, DateOnly Date, DateTime? FirstInUtc, DateTime? LastOutUtc, int Count);

    private Task<List<PunchSummary>> PunchSummaryAsync(DateOnly start, DateOnly end, Guid[]? ids, CancellationToken ct)
    {
        var punches = database.HrmPunches.AsNoTracking().Where(row => row.WorkDate >= start && row.WorkDate <= end);
        if (ids is not null) punches = punches.Where(row => Enumerable.Contains(ids, row.EmployeeId));
        return punches.GroupBy(row => new { row.EmployeeId, row.WorkDate }).Select(group => new PunchSummary(
            group.Key.EmployeeId, group.Key.WorkDate,
            group.Min(row => row.Direction == "In" && row.Source == CorrectionOverrideSource ? (DateTime?)row.PunchedAtUtc : null)
                ?? group.Min(row => row.Direction == "In" ? (DateTime?)row.PunchedAtUtc : null),
            group.Max(row => row.Direction == "Out" && row.Source == CorrectionOverrideSource ? (DateTime?)row.PunchedAtUtc : null)
                ?? group.Max(row => row.Direction == "Out" ? (DateTime?)row.PunchedAtUtc : null), group.Count())).ToListAsync(ct);
    }

    private static TimeOnly? LocalTime(DateTime? utc) => utc.HasValue ? TimeOnly.FromDateTime(utc.Value + VietnamOffset) : null;
    private static PunchView ToPunchView(HrmPunch row) => new(row.Id, row.WorkDate, row.PunchedAtUtc, row.Direction, row.Source, row.DistanceMeters);
    #endregion
}
