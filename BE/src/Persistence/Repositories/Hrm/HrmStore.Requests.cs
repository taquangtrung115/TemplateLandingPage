namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<RequestView>>> ListRequestsAsync(string? kind, string? status, bool self, int? page, CancellationToken ct, string? deadline = null)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<RequestView>>();
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking();
        var requests = database.HrmRequests.AsNoTracking()
            .Where(row => (kind == null || row.Kind == kind) && (status == null || row.Status == status));
        return await ReadRequestRowsAsync(requests, employees, page, ct, deadline);
    }

    public async Task<Result<IReadOnlyList<VehicleView>>> ListVehiclesAsync(bool self, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<VehicleView>>();
        return Result.Success<IReadOnlyList<VehicleView>>(await database.HrmVehicles.AsNoTracking().Where(row => !self || row.IsActive)
            .OrderBy(row => row.Code).Take(250).Select(row => new VehicleView(row.Id, row.Code, row.Name, row.Seats, row.IsActive, row.Revision)).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<LeaveBalanceView>>> ListLeaveBalancesAsync(int? year, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<LeaveBalanceView>>();
        var target = year ?? LeaveYear(Today, await ReadLeavePolicyAsync(ct));
        return Result.Success<IReadOnlyList<LeaveBalanceView>>(await database.HrmLeaveBalances.AsNoTracking().Where(row => row.Year == target)
            .OrderBy(row => row.EmployeeId).Skip(Offset(page)).Take(Rows)
            .Select(row => new LeaveBalanceView(row.EmployeeId, row.Year, row.EntitledDays, row.UsedDays, row.Revision,
                row.CompensatoryEntitledDays, row.CompensatoryUsedDays)).ToListAsync(ct));
    }
    #endregion

    #region Requests and review
    public Task<Result<Guid>> SubmitRequestAsync(RequestInput input, Guid? employeeId, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Kind is not ("Leave" or "Overtime" or "Trip" or "Vehicle" or "Welfare" or "Insurance" or "Correction")
            || !Required(input.Subject, 160) || !Fits(input.Note, 1000) || !ValidDate(input.StartDate) || !ValidDate(input.EndDate)
            || input.EndDate < input.StartDate || input.EndDate.DayNumber - input.StartDate.DayNumber > 366
            || !Money(input.Quantity)) return Invalid<Guid>("Kiểm tra loại đơn, tiêu đề, thời gian và số lượng.");
        var policy = await ReadLeavePolicyAsync(ct);
        if (employeeId.HasValue && policy?.AllowProxyRequests == false) return Denied<Guid>();
        var employees = employeeId.HasValue
            ? database.HrmEmployees.AsNoTracking().Where(row => row.Id == employeeId && row.Status != "Terminated")
            : SelfEmployees();
        var employee = await employees.Select(row => new { row.Id, row.ManagerId }).SingleOrDefaultAsync(ct);
        if (employee is null) return Missing<Guid>("Tài khoản chưa được liên kết với hồ sơ nhân viên.");
        if (AffectsAttendance(input.Kind) && await IsLockedAsync(input.StartDate, AttendanceEndDate(input.Kind, input.StartDate, input.EndDate), ct))
            return Conflict<Guid>("Kỳ công đã chốt.");

        var quantity = input.Quantity;
        if (input.Kind == "Welfare")
        {
            var benefitPolicy = await database.HrmBenefitPolicies.AsNoTracking().Where(row => row.Id == input.BenefitPolicyId && row.IsActive)
                .Select(row => new { row.Amount }).SingleOrDefaultAsync(ct);
            if (benefitPolicy is null || input.StartDate != input.EndDate) return Invalid<Guid>("Chọn chế độ phúc lợi và ngày sự kiện.");
            quantity = benefitPolicy.Amount;
        }
        if (input.Kind == "Insurance" && (!IsBenefitType(input.BenefitType) ||
            (input.BenefitType != "Maternity" && (quantity <= 0 || quantity > 366 || quantity * 2 != decimal.Truncate(quantity * 2)
                || quantity > input.EndDate.DayNumber - input.StartDate.DayNumber + 1))))
            return Invalid<Guid>("Chọn chế độ và số ngày đề nghị hợp lệ.");
        if (input.Kind == "Leave")
        {
            if (input.LeaveType is not (null or "Annual" or "Compensatory"))
                return Invalid<Guid>("Chọn phép năm hoặc phép bù.");
            if (LeaveYear(input.StartDate, policy) != LeaveYear(input.EndDate, policy))
                return Invalid<Guid>("Tạo đơn riêng cho từng kỳ quỹ phép.");
            quantity = await LeaveDaysAsync(employee.Id, input.StartDate, input.EndDate, ct);
            if (quantity == 0) return Invalid<Guid>("Khoảng nghỉ cần có ca làm việc đã phân và không trùng ngày lễ.");
        }
        if (input.Kind is "Overtime" or "Vehicle" or "Correction")
        {
            if (input.StartTime is not TimeOnly startTime || input.EndTime is not TimeOnly endTime)
                return Invalid<Guid>("Nhập giờ bắt đầu và giờ kết thúc hợp lệ.");
            var start = input.StartDate.ToDateTime(startTime);
            var end = input.EndDate.ToDateTime(endTime);
            if (start >= end) return Invalid<Guid>("Nhập giờ bắt đầu và giờ kết thúc hợp lệ.");
            if (input.Kind == "Vehicle" && (!input.VehicleId.HasValue || !await database.HrmVehicles.AsNoTracking()
                .AnyAsync(row => row.Id == input.VehicleId && row.IsActive, ct))) return Invalid<Guid>("Xe không hoạt động.");
            if (input.Kind == "Correction" && (end - start >= TimeSpan.FromDays(1)
                || !await IsCorrectionWindowValidAsync(employee.Id, input.StartDate, end, ct)))
                return Invalid<Guid>("Hai mốc giờ giải trình phải đã qua và thuộc cùng ngày công hoặc ca đêm đã phân.");
            if (input.Kind == "Overtime")
            {
                var duration = end - start;
                quantity = Math.Round((decimal)duration.TotalHours, 2);
                if (quantity <= 0 || duration > TimeSpan.FromHours(12)) return Invalid<Guid>("Số giờ tăng ca phải lớn hơn 0 và tối đa 12 giờ.");
            }
        }

        var row = new HrmRequest { EmployeeId = employee.Id, Kind = input.Kind, Subject = Clean(input.Subject), Note = Clean(input.Note),
            StartDate = input.StartDate, EndDate = input.EndDate, StartTime = input.StartTime, EndTime = input.EndTime,
            VehicleId = input.Kind == "Vehicle" ? input.VehicleId : null, Quantity = quantity, CreatedAtUtc = Now,
            LeaveType = input.Kind == "Leave" ? input.LeaveType ?? "Annual" : null,
            LeaveYear = input.Kind == "Leave" ? LeaveYear(input.StartDate, policy) : null,
            SubmittedByUserId = employeeId.HasValue ? actor.UserId : null,
            BenefitPolicyId = input.Kind == "Welfare" ? input.BenefitPolicyId : null, BenefitType = input.Kind == "Insurance" ? input.BenefitType! : "" };
        var workflow = await PrepareWorkflowAsync(policy, row.Kind, employee.Id, employee.ManagerId, ct);
        if (workflow.IsFailure) return Result.Failure<Guid>(workflow.Error);
        if (workflow.Value is { } configured)
        {
            SetWorkflow(row, configured);
            SetApprovalDeadline(row, configured, row.CreatedAtUtc);
        }
        database.HrmRequests.Add(row);
        return Result.Success(row.Id);
    }, ct, employeeId.HasValue ? Access.Admin : Access.Employee);

    public Task<Result<bool>> ReviewRequestAsync(Guid id, ReviewRequestInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Decision is not ("Approved" or "Rejected" or "Disbursed") || !Fits(input.Note, 1000))
            return Invalid<bool>("Chọn thao tác xử lý đơn.");
        var row = await database.HrmRequests.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        var canPay = row.Status == "Approved" && (row.PayoutMode is "Cash" or "Agency");
        if (input.Decision == "Disbursed" ? !canPay : row.Status != "Pending")
            return Conflict<bool>("Thao tác không phù hợp với trạng thái đơn.");
        if (row.PendingApproverUserId.HasValue)
            return Conflict<bool>("Đơn đang chờ cấp duyệt được chỉ định.");
        if (ReadWorkflow(row) is { } workflow && row.ApprovalStep < workflow.Stages.Length && row.Status == "Pending")
        {
            AdvanceWorkflow(row, workflow, input.Decision!, input.Note);
            return Result.Success(true);
        }
        if (input.Decision == "Approved")
        {
            var result = row.Kind is "Welfare" or "Insurance" ? await ResolveBenefitAsync(row, input, ct) : await ApplyRequestAsync(row, ct);
            if (result.IsFailure) return result;
        }

        row.Status = input.Decision;
        row.ReviewNote = Clean(input.Note);
        row.ReviewedByUserId = actor.UserId;
        row.ReviewedAtUtc = Now;
        row.Revision++;
        return Result.Success(true);
    }, ct);

    public Task<Result<bool>> CancelRequestAsync(Guid id, ReviewRequestInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var employeeId = await SelfEmployeeIdAsync(ct);
        if (!employeeId.HasValue) return Missing<bool>();
        var row = await database.HrmRequests.SingleOrDefaultAsync(entry => entry.Id == id && entry.EmployeeId == employeeId, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        if (row.Status != "Pending" && !(row.Status == "Approved" && (row.Kind is "Leave" or "Overtime" or "Trip" or "Vehicle") && row.StartDate > Today))
            return Conflict<bool>("Đơn đã xử lý và không thể hủy.");
        if (row.Status == "Approved")
        {
            if (AffectsAttendance(row.Kind) && await IsLockedAsync(row.StartDate, AttendanceEndDate(row.Kind, row.StartDate, row.EndDate), ct))
                return Conflict<bool>("Kỳ công đã chốt.");
            if (row.Kind == "Leave")
            {
                var year = row.LeaveYear ?? row.StartDate.Year;
                var balance = await database.HrmLeaveBalances.SingleAsync(entry => entry.EmployeeId == row.EmployeeId && entry.Year == year, ct);
                if (row.LeaveType == "Compensatory") balance.CompensatoryUsedDays -= row.Quantity;
                else balance.UsedDays -= row.Quantity;
                balance.Revision++;
            }
        }
        row.Status = "Cancelled";
        row.PendingApproverUserId = null;
        row.ApprovalDueAtUtc = null;
        row.Revision++;
        return Result.Success(true);
    }, ct, Access.Employee);

    private async Task<Result<bool>> ApplyRequestAsync(HrmRequest row, CancellationToken ct)
    {
        if (AffectsAttendance(row.Kind) && await IsLockedAsync(row.StartDate, AttendanceEndDate(row.Kind, row.StartDate, row.EndDate), ct))
            return Conflict<bool>("Kỳ công đã chốt.");
        if ((row.Kind is "Leave" or "Trip") && await database.HrmRequests.AsNoTracking().AnyAsync(entry => entry.EmployeeId == row.EmployeeId
            && (entry.Kind == "Leave" || entry.Kind == "Trip") && entry.Status == "Approved"
            && entry.StartDate <= row.EndDate && entry.EndDate >= row.StartDate, ct))
            return Conflict<bool>("Nhân viên đã có đơn phép hoặc công tác được duyệt trong khoảng này.");

        switch (row.Kind)
        {
            case "Leave":
                var days = await LeaveDaysAsync(row.EmployeeId, row.StartDate, row.EndDate, ct);
                var balanceYear = row.LeaveYear ?? row.StartDate.Year;
                var leavePolicy = await ReadLeavePolicyAsync(ct);
                var activeYear = LeaveYear(Today, leavePolicy);
                if (row.LeaveType != "Compensatory" && leavePolicy?.CarryoverLimit > 0 && balanceYear < activeYear
                    && await database.HrmLeaveBalances.AnyAsync(entry => entry.EmployeeId == row.EmployeeId && entry.Year == activeYear, ct))
                    return Conflict<bool>("Quỹ phép năm cũ đã chuyển kỳ. Đối soát số dư trước khi xử lý đơn cũ.");
                var balance = await database.HrmLeaveBalances.SingleOrDefaultAsync(entry => entry.EmployeeId == row.EmployeeId
                    && entry.Year == balanceYear, ct);
                var compensatory = row.LeaveType == "Compensatory";
                var available = balance is null ? 0 : compensatory
                    ? balance.CompensatoryEntitledDays - balance.CompensatoryUsedDays
                    : balance.EntitledDays - balance.UsedDays;
                if (days == 0 || balance is null || available < days)
                    return Conflict<bool>("Không đủ quỹ phép hoặc khoảng thời gian không còn ca làm việc.");
                row.Quantity = days;
                if (compensatory) balance.CompensatoryUsedDays += days;
                else balance.UsedDays += days;
                balance.Revision++;
                break;
            case "Overtime":
                return await ValidateOvertimeAsync(row, ct);
            case "Vehicle":
                if (!await database.HrmVehicles.AsNoTracking().AnyAsync(vehicle => vehicle.Id == row.VehicleId && vehicle.IsActive, ct))
                    return Conflict<bool>("Xe đã ngừng hoạt động.");
                if (await database.HrmRequests.AsNoTracking().AnyAsync(entry => entry.VehicleId == row.VehicleId && entry.Status == "Approved" &&
                    (entry.StartDate < row.EndDate || entry.StartDate == row.EndDate && entry.StartTime < row.EndTime)
                    && (entry.EndDate > row.StartDate || entry.EndDate == row.StartDate && entry.EndTime > row.StartTime), ct))
                    return Conflict<bool>("Xe đã được đặt trong khung giờ này.");
                break;
            case "Correction":
                return await ApplyCorrectionAsync(row, ct);
        }
        return Result.Success(true);
    }

    private async Task<Result<bool>> ValidateOvertimeAsync(HrmRequest request, CancellationToken ct)
    {
        var start = request.StartDate.ToDateTime(request.StartTime!.Value);
        var end = request.EndDate.ToDateTime(request.EndTime!.Value);
        var firstYear = new DateOnly(start.Year, 1, 1);
        var afterLastYear = new DateOnly(end.Year + 1, 1, 1);
        var approved = await database.HrmRequests.AsNoTracking().Where(row => row.EmployeeId == request.EmployeeId
            && row.Kind == "Overtime" && row.Status == "Approved" && row.EndDate >= firstYear && row.StartDate < afterLastYear)
            .Select(row => new { row.StartDate, row.StartTime, row.EndDate, row.EndTime, row.Quantity }).ToListAsync(ct);

        var windows = approved.Select(row => (Start: row.StartDate.ToDateTime(row.StartTime!.Value),
            End: row.EndDate.ToDateTime(row.EndTime!.Value), Hours: row.Quantity)).ToArray();
        if (windows.Any(window => window.Start < end && window.End > start))
            return Conflict<bool>("Khung tăng ca trùng với đơn đã duyệt.");

        var approvedHours = windows.SelectMany(window => SplitOvertimeHours(window.Start, window.End, window.Hours)).ToArray();
        var requestedHours = SplitOvertimeHours(start, end, request.Quantity).ToArray();
        foreach (var month in requestedHours.GroupBy(item => (item.Date.Year, item.Date.Month)))
        {
            var yearHours = approvedHours.Where(item => item.Date.Year == month.Key.Year).ToArray();
            var otherRequestedHours = requestedHours.Where(item => item.Date.Year == month.Key.Year && item.Date.Month != month.Key.Month).Sum(item => item.Hours);
            if (!HrmAttendanceCalculator.IsWithinOvertimeLimit(month.Sum(item => item.Hours),
                yearHours.Where(item => item.Date.Month == month.Key.Month).Sum(item => item.Hours),
                yearHours.Sum(item => item.Hours) + otherRequestedHours))
                return Conflict<bool>("Vượt giới hạn tăng ca 40 giờ/tháng hoặc 200 giờ/năm.");
        }
        return Result.Success(true);
    }

    private static IEnumerable<(DateTime Date, decimal Hours)> SplitOvertimeHours(DateTime start, DateTime end, decimal quantity)
    {
        var firstDayHours = start.Date == end.Date ? quantity : Math.Round((decimal)(start.Date.AddDays(1) - start).TotalHours, 2);
        if (firstDayHours > 0) yield return (start.Date, firstDayHours);
        if (quantity > firstDayHours) yield return (end.Date, quantity - firstDayHours);
    }

    private async Task<bool> IsCorrectionWindowValidAsync(Guid employeeId, DateOnly workDate, DateTime localEnd, CancellationToken ct)
    {
        if (localEnd > Now + VietnamOffset) return false;
        return DateOnly.FromDateTime(localEnd) == workDate || await ResolveWorkDateAsync(employeeId, localEnd - VietnamOffset, ct) == workDate;
    }

    private async Task<Result<bool>> ApplyCorrectionAsync(HrmRequest request, CancellationToken ct)
    {
        var end = request.EndDate.ToDateTime(request.EndTime!.Value);
        if (!await IsCorrectionWindowValidAsync(request.EmployeeId, request.StartDate, end, ct))
            return Conflict<bool>("Ca làm đã thay đổi hoặc mốc giờ giải trình không thuộc ngày công này.");

        var branchId = await database.HrmEmployees.AsNoTracking().Where(row => row.Id == request.EmployeeId)
            .Select(row => row.BranchId).SingleAsync(ct);
        var overrides = await database.HrmPunches.Where(row => row.EmployeeId == request.EmployeeId && row.WorkDate == request.StartDate
            && row.Source == CorrectionOverrideSource).ToDictionaryAsync(row => row.Direction, ct);
        SetPunch("In", request.StartDate.ToDateTime(request.StartTime!.Value));
        SetPunch("Out", end);
        return Result.Success(true);

        void SetPunch(string direction, DateTime localTime)
        {
            // Keep the original punches and review history while replacing the effective pair used by attendance.
            if (!overrides.TryGetValue(direction, out var punch))
            {
                punch = new HrmPunch { EmployeeId = request.EmployeeId, WorkDate = request.StartDate,
                    RequestId = Guid.NewGuid(), Direction = direction, Source = CorrectionOverrideSource };
                database.HrmPunches.Add(punch);
            }
            punch.BranchId = branchId;
            punch.PunchedAtUtc = DateTime.SpecifyKind(localTime - VietnamOffset, DateTimeKind.Utc);
            punch.RecordedByUserId = actor.UserId!.Value;
        }
    }

    private static DateOnly AttendanceEndDate(string kind, DateOnly start, DateOnly end) => kind is "Correction" or "Overtime" ? start : end;
    #endregion

    #region Vehicles and balances
    public Task<Result<Guid>> SaveVehicleAsync(Guid id, VehicleInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Code, 80) || !Required(input.Name, 160) || input.Seats is < 1 or > 100)
            return Invalid<Guid>("Nhập biển số, tên xe và số ghế.");
        var row = id == Guid.Empty ? new HrmVehicle() : await database.HrmVehicles.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.Seats = input.Seats;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmVehicles.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<bool>> SaveLeaveBalanceAsync(Guid id, LeaveBalanceInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Year is < 1900 or > 2100 || input.EntitledDays is < 0 or > 366 || decimal.Round(input.EntitledDays, 2) != input.EntitledDays)
            return Invalid<bool>("Kiểm tra năm và quỹ phép.");
        if (input.CompensatoryEntitledDays is decimal comp
            && (comp is < 0 or > 366 || decimal.Round(comp, 2) != comp)) return Invalid<bool>("Kiểm tra quỹ phép bù.");
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == id, ct)) return Missing<bool>();
        var row = await database.HrmLeaveBalances.SingleOrDefaultAsync(entry => entry.EmployeeId == id && entry.Year == input.Year, ct);
        if ((row?.Revision ?? 0) != input.ExpectedRevision) return Stale<bool>();
        if (input.EntitledDays < (row?.UsedDays ?? 0)) return Conflict<bool>("Quỹ phép mới thấp hơn số ngày đã dùng.");
        if (input.CompensatoryEntitledDays is decimal compDays && compDays < (row?.CompensatoryUsedDays ?? 0))
            return Conflict<bool>("Quỹ phép bù mới thấp hơn số ngày đã dùng.");
        if (row is null)
        {
            row = new HrmLeaveBalance { EmployeeId = id, Year = input.Year, EntitledDays = input.EntitledDays,
                CompensatoryEntitledDays = input.CompensatoryEntitledDays ?? 0 };
            database.HrmLeaveBalances.Add(row);
        }
        else
        {
            row.EntitledDays = input.EntitledDays;
            row.CompensatoryEntitledDays = input.CompensatoryEntitledDays ?? row.CompensatoryEntitledDays;
            row.Revision++;
        }
        return Result.Success(true);
    }, ct);

    private Task<int> LeaveDaysAsync(Guid employeeId, DateOnly start, DateOnly end, CancellationToken ct) =>
        database.HrmShiftAssignments.AsNoTracking().CountAsync(row => row.EmployeeId == employeeId && row.WorkDate >= start && row.WorkDate <= end
            && !database.HrmHolidays.Any(holiday => holiday.HolidayDate == row.WorkDate), ct);

    private static bool AffectsAttendance(string kind) => kind is "Leave" or "Trip" or "Overtime" or "Correction";
    #endregion
}
