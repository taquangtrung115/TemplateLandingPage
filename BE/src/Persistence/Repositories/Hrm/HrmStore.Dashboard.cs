namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Dashboard;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Dashboard query
    public async Task<Result<DashboardView>> GetDashboardAsync(string? chartScope, Guid? departmentId, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<DashboardView>();
        if (chartScope is not (null or "week" or "month" or "prev")) return Invalid<DashboardView>("Khoảng biểu đồ không hợp lệ.");
        var today = Today;
        var end = chartScope == "prev" ? today.AddDays(-7) : today;
        var start = chartScope == "month" ? new DateOnly(today.Year, today.Month, 1) : end.AddDays(-6);
        var earliest = start < today ? start : today;
        var active = database.HrmEmployees.AsNoTracking().Where(row => row.Status != "Terminated" && row.HireDate <= today);
        if (departmentId.HasValue) active = active.Where(row => row.DepartmentId == departmentId);
        var headcount = await active.CountAsync(ct);
        var expiry = today.AddDays(30);
        var expiring = await database.HrmLaborContracts.AsNoTracking().CountAsync(row => row.Status == "Active" && row.EffectiveTo >= today
            && row.EffectiveTo <= expiry && active.Any(employee => employee.Id == row.EmployeeId), ct);
        var candidates = await database.HrmCandidates.AsNoTracking().CountAsync(row => row.Stage != "Hired" && row.Stage != "Rejected"
            && (!departmentId.HasValue || database.HrmJobPostings.Any(job => job.Id == row.JobId && job.DepartmentId == departmentId)), ct);
        var pending = await database.HrmRequests.AsNoTracking().CountAsync(row => row.Status == "Pending" && active.Any(employee => employee.Id == row.EmployeeId), ct);

        var todayPeople = await (from employee in active
                                 join department in database.HrmDepartments.AsNoTracking() on employee.DepartmentId equals department.Id
                                 join position in database.HrmPositions.AsNoTracking() on employee.PositionId equals position.Id
                                 orderby employee.EmployeeCode, employee.Id
                                 select new { Employee = employee, Department = department.Name, Position = position.Name }).Take(100).ToListAsync(ct);
        var shifts = await (from assignment in database.HrmShiftAssignments.AsNoTracking()
                            join shift in database.HrmShiftDefinitions.AsNoTracking() on assignment.ShiftId equals shift.Id
                            join employee in active on assignment.EmployeeId equals employee.Id
                            where assignment.WorkDate >= earliest && assignment.WorkDate <= today
                            select new { assignment.WorkDate, assignment.EmployeeId, shift.Code, shift.StartTime, shift.GraceMinutes }).ToListAsync(ct);
        var relevantPunches = database.HrmPunches.AsNoTracking().Where(row => row.WorkDate >= earliest && row.WorkDate <= today
            && row.Direction == "In" && active.Any(employee => employee.Id == row.EmployeeId));
        var punches = await relevantPunches.GroupBy(row => new { row.EmployeeId, row.WorkDate }).Select(group => new
        {
            group.Key.EmployeeId, group.Key.WorkDate,
            FirstIn = group.Min(row => row.Source == CorrectionOverrideSource ? (DateTime?)row.PunchedAtUtc : null)
                ?? group.Min(row => row.PunchedAtUtc)
        }).ToDictionaryAsync(row => (row.EmployeeId, row.WorkDate), row => row.FirstIn, ct);
        var away = await database.HrmRequests.AsNoTracking().Where(row => row.Status == "Approved" && (row.Kind == "Leave" || row.Kind == "Trip")
            && row.StartDate <= today && row.EndDate >= earliest && active.Any(employee => employee.Id == row.EmployeeId))
            .Select(row => new { row.EmployeeId, row.StartDate, row.EndDate, row.Kind }).ToListAsync(ct);
        var shiftByDate = shifts.ToDictionary(row => (row.EmployeeId, row.WorkDate));
        var awayByDay = Enumerable.Range(0, today.DayNumber - earliest.DayNumber + 1).Select(earliest.AddDays)
            .ToDictionary(day => day, day => away.Where(row => row.StartDate <= day && row.EndDate >= day)
                .GroupBy(row => row.EmployeeId).ToDictionary(group => group.Key, group => group.First().Kind));
        var arrivalsByDay = punches.ToLookup(row => row.Key.WorkDate);
        var series = Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(start.AddDays).Select(day =>
        {
            var dayAway = awayByDay[day];
            var arrivals = arrivalsByDay[day].Where(row => !dayAway.ContainsKey(row.Key.EmployeeId)).ToArray();
            var late = arrivals.Count(row => shiftByDate.TryGetValue(row.Key, out var shift) &&
                row.Value + VietnamOffset > day.ToDateTime(shift.StartTime).AddMinutes(shift.GraceMinutes));
            return new AttendanceChartView(day, arrivals.Length - late, dayAway.Count, late);
        }).ToArray();
        var employees = todayPeople.Select(row =>
        {
            var employee = row.Employee;
            var key = (employee.Id, today);
            var shift = shiftByDate.GetValueOrDefault(key);
            var first = punches.TryGetValue(key, out var arrival) ? (DateTime?)arrival : null;
            var status = awayByDay[today].GetValueOrDefault(employee.Id)
                ?? (first is null ? employee.Status is "Onboarding" or "Probation" ? employee.Status : "NoPunch"
                    : shift is not null && first.Value + VietnamOffset > today.ToDateTime(shift.StartTime).AddMinutes(shift.GraceMinutes) ? "Late" : "Present");
            return new EmployeeStatusView(employee.Id, employee.EmployeeCode, employee.FullName, employee.WorkEmail,
                row.Department, row.Position, shift?.Code, first, status, employee.IsDemo);
        }).ToArray();

        var announcements = await database.HrmAnnouncements.AsNoTracking().OrderByDescending(row => row.PublishedAtUtc).ThenBy(row => row.Id)
            .Take(5).Select(row => new AnnouncementView(row.Id, row.Title, row.Summary, row.Category, row.PublishedAtUtc, row.IsDemo)).ToListAsync(ct);
        var after = today.AddDays(14);
        var events = await database.HrmScheduleEvents.AsNoTracking().Where(row => row.EventDate >= today && row.EventDate <= after)
            .OrderBy(row => row.EventDate).ThenBy(row => row.StartTime).ThenBy(row => row.Id).Take(8)
            .Select(row => new EventView(row.Id, row.Title, row.Description, row.Priority, row.EventDate, row.StartTime, row.EndTime, row.IsDemo)).ToListAsync(ct);
        return Result.Success(new DashboardView(today, headcount, expiring, awayByDay[today].Count, candidates, series, employees, announcements, events, pending));
    }
    #endregion

    #region Publishing
    public Task<Result<Guid>> CreateAnnouncementAsync(AnnouncementInput input, CancellationToken ct) => WriteAsync(() =>
    {
        if (!Required(input.Title, 160) || !Required(input.Summary, 1000) || input.Category is not ("General" or "Policy" or "Recruitment" or "Event" or "Welfare"))
            return Task.FromResult(Invalid<Guid>("Nhập tiêu đề, nội dung và loại bản tin."));
        var row = new HrmAnnouncement { Title = Clean(input.Title), Summary = Clean(input.Summary), Category = input.Category, PublishedAtUtc = Now };
        database.HrmAnnouncements.Add(row);
        return Task.FromResult(Result.Success(row.Id));
    }, ct);

    public Task<Result<Guid>> CreateEventAsync(EventInput input, CancellationToken ct) => WriteAsync(() =>
    {
        if (!Required(input.Title, 160) || !Fits(input.Description, 4000) || input.Priority is not ("Critical" or "Urgent" or "Routine")
            || !ValidDate(input.EventDate) || input.EndTime <= input.StartTime)
            return Task.FromResult(Invalid<Guid>("Kiểm tra tiêu đề, mức ưu tiên, ngày và giờ sự kiện."));
        var row = new HrmScheduleEvent { Title = Clean(input.Title), Description = Clean(input.Description), Priority = input.Priority,
            EventDate = input.EventDate, StartTime = input.StartTime, EndTime = input.EndTime };
        database.HrmScheduleEvents.Add(row);
        return Task.FromResult(Result.Success(row.Id));
    }, ct);
    #endregion
}
