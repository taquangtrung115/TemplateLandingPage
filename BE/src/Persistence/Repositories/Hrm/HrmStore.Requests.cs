namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Queries
    public async Task<Result<IReadOnlyList<RequestView>>> ListRequestsAsync(string? kind, string? status, bool self, int? page, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<RequestView>>();
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking();
        var query = from row in database.HrmRequests.AsNoTracking()
                    join employee in employees on row.EmployeeId equals employee.Id
                    where (kind == null || row.Kind == kind) && (status == null || row.Status == status)
                    orderby row.CreatedAtUtc descending, row.Id
                    select new RequestView(row.Id, row.EmployeeId, employee.FullName, row.VehicleId, row.Kind, row.Subject, row.Note, row.StartDate,
                        row.EndDate, row.StartTime, row.EndTime, row.Quantity, row.Status, row.ReviewNote, row.CreatedAtUtc, row.Revision,
                        row.BenefitPolicyId, row.BenefitType, row.PayoutMode, row.ApprovedAmount, row.InsuranceReferenceSalary, row.ChildCount);
        return Result.Success<IReadOnlyList<RequestView>>(await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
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
        var target = year ?? Today.Year;
        return Result.Success<IReadOnlyList<LeaveBalanceView>>(await database.HrmLeaveBalances.AsNoTracking().Where(row => row.Year == target)
            .OrderBy(row => row.EmployeeId).Skip(Offset(page)).Take(Rows)
            .Select(row => new LeaveBalanceView(row.EmployeeId, row.Year, row.EntitledDays, row.UsedDays, row.Revision)).ToListAsync(ct));
    }
    #endregion

    #region Requests and review
    public Task<Result<Guid>> SubmitRequestAsync(RequestInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Kind is not ("Leave" or "Overtime" or "Trip" or "Vehicle" or "Welfare" or "Insurance" or "Correction")
            || !Required(input.Subject, 160) || !Fits(input.Note, 1000) || !ValidDate(input.StartDate) || !ValidDate(input.EndDate)
            || input.EndDate < input.StartDate || input.EndDate.DayNumber - input.StartDate.DayNumber > 366
            || !Money(input.Quantity)) return Invalid<Guid>("Kiểm tra loại đơn, tiêu đề, thời gian và số lượng.");
        var employee = await SelfEmployees().Select(row => new { row.Id }).SingleOrDefaultAsync(ct);
        if (employee is null) return Missing<Guid>("Tài khoản chưa được liên kết với hồ sơ nhân viên.");
        if (AffectsAttendance(input.Kind) && await IsLockedAsync(input.StartDate, input.EndDate, ct)) return Conflict<Guid>("Kỳ công đã chốt.");

        var quantity = input.Quantity;
        if (input.Kind == "Welfare")
        {
            var policy = await database.HrmBenefitPolicies.AsNoTracking().Where(row => row.Id == input.BenefitPolicyId && row.IsActive)
                .Select(row => new { row.Amount }).SingleOrDefaultAsync(ct);
            if (policy is null || input.StartDate != input.EndDate) return Invalid<Guid>("Chọn chế độ phúc lợi và ngày sự kiện.");
            quantity = policy.Amount;
        }
        if (input.Kind == "Insurance" && (!IsBenefitType(input.BenefitType) ||
            (input.BenefitType != "Maternity" && (quantity <= 0 || quantity > 366 || quantity * 2 != decimal.Truncate(quantity * 2)
                || quantity > input.EndDate.DayNumber - input.StartDate.DayNumber + 1))))
            return Invalid<Guid>("Chọn chế độ và số ngày đề nghị hợp lệ.");
        if (input.Kind == "Leave")
        {
            if (input.StartDate.Year != input.EndDate.Year) return Invalid<Guid>("Tạo đơn riêng cho từng năm phép.");
            quantity = await LeaveDaysAsync(employee.Id, input.StartDate, input.EndDate, ct);
            if (quantity == 0) return Invalid<Guid>("Khoảng nghỉ cần có ca làm việc đã phân và không trùng ngày lễ.");
        }
        if (input.Kind is "Overtime" or "Vehicle" or "Correction")
        {
            if (!input.StartTime.HasValue || !input.EndTime.HasValue || input.StartDate.ToDateTime(input.StartTime.Value) >= input.EndDate.ToDateTime(input.EndTime.Value))
                return Invalid<Guid>("Nhập giờ bắt đầu và giờ kết thúc hợp lệ.");
            if (input.Kind == "Vehicle" && (!input.VehicleId.HasValue || !await database.HrmVehicles.AsNoTracking()
                .AnyAsync(row => row.Id == input.VehicleId && row.IsActive, ct))) return Invalid<Guid>("Xe không hoạt động.");
            if (input.Kind == "Correction" && (input.StartDate != input.EndDate || input.EndDate.ToDateTime(input.EndTime.Value) > Now + VietnamOffset))
                return Invalid<Guid>("Giải trình cần hai mốc giờ đã qua trong cùng ngày công.");
            if (input.Kind == "Overtime")
            {
                if (input.StartDate != input.EndDate) return Invalid<Guid>("Đăng ký tăng ca theo từng ngày.");
                quantity = Math.Round((decimal)(input.EndTime.Value - input.StartTime.Value).TotalHours, 2);
                if (quantity <= 0 || quantity > 12) return Invalid<Guid>("Số giờ tăng ca phải lớn hơn 0 và tối đa 12 giờ.");
            }
        }

        var row = new HrmRequest { EmployeeId = employee.Id, Kind = input.Kind, Subject = Clean(input.Subject), Note = Clean(input.Note),
            StartDate = input.StartDate, EndDate = input.EndDate, StartTime = input.StartTime, EndTime = input.EndTime,
            VehicleId = input.Kind == "Vehicle" ? input.VehicleId : null, Quantity = quantity, CreatedAtUtc = Now,
            BenefitPolicyId = input.Kind == "Welfare" ? input.BenefitPolicyId : null, BenefitType = input.Kind == "Insurance" ? input.BenefitType! : "" };
        database.HrmRequests.Add(row);
        return Result.Success(row.Id);
    }, ct, Access.Employee);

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
            if (AffectsAttendance(row.Kind) && await IsLockedAsync(row.StartDate, row.EndDate, ct)) return Conflict<bool>("Kỳ công đã chốt.");
            if (row.Kind == "Leave")
            {
                var balance = await database.HrmLeaveBalances.SingleAsync(entry => entry.EmployeeId == row.EmployeeId && entry.Year == row.StartDate.Year, ct);
                balance.UsedDays -= row.Quantity;
                balance.Revision++;
            }
        }
        row.Status = "Cancelled";
        row.Revision++;
        return Result.Success(true);
    }, ct, Access.Employee);

    private async Task<Result<bool>> ApplyRequestAsync(HrmRequest row, CancellationToken ct)
    {
        if (AffectsAttendance(row.Kind) && await IsLockedAsync(row.StartDate, row.EndDate, ct)) return Conflict<bool>("Kỳ công đã chốt.");
        if ((row.Kind is "Leave" or "Trip") && await database.HrmRequests.AsNoTracking().AnyAsync(entry => entry.EmployeeId == row.EmployeeId
            && (entry.Kind == "Leave" || entry.Kind == "Trip") && entry.Status == "Approved"
            && entry.StartDate <= row.EndDate && entry.EndDate >= row.StartDate, ct))
            return Conflict<bool>("Nhân viên đã có đơn phép hoặc công tác được duyệt trong khoảng này.");

        switch (row.Kind)
        {
            case "Leave":
                var days = await LeaveDaysAsync(row.EmployeeId, row.StartDate, row.EndDate, ct);
                var balance = await database.HrmLeaveBalances.SingleOrDefaultAsync(entry => entry.EmployeeId == row.EmployeeId
                    && entry.Year == row.StartDate.Year, ct);
                if (days == 0 || balance is null || balance.EntitledDays - balance.UsedDays < days)
                    return Conflict<bool>("Không đủ quỹ phép hoặc khoảng thời gian không còn ca làm việc.");
                row.Quantity = days;
                balance.UsedDays += days;
                balance.Revision++;
                break;
            case "Overtime":
                var month = new DateOnly(row.StartDate.Year, row.StartDate.Month, 1);
                var year = new DateOnly(row.StartDate.Year, 1, 1);
                var through = year.AddYears(1);
                var approved = await database.HrmRequests.AsNoTracking().Where(entry => entry.EmployeeId == row.EmployeeId
                    && entry.Kind == "Overtime" && entry.Status == "Approved" && entry.StartDate >= year && entry.StartDate < through)
                    .Select(entry => new { entry.StartDate, entry.StartTime, entry.EndTime, entry.Quantity }).ToListAsync(ct);
                var sameDay = approved.Where(entry => entry.StartDate == row.StartDate).ToArray();
                if (sameDay.Any(entry => entry.StartTime < row.EndTime && entry.EndTime > row.StartTime))
                    return Conflict<bool>("Khung tăng ca trùng với đơn đã duyệt.");
                if (!HrmAttendanceCalculator.IsWithinOvertimeLimit(row.Quantity,
                    approved.Where(entry => entry.StartDate >= month && entry.StartDate < month.AddMonths(1)).Sum(entry => entry.Quantity),
                    approved.Sum(entry => entry.Quantity))) return Conflict<bool>("Vượt giới hạn tăng ca 40 giờ/tháng hoặc 200 giờ/năm.");
                break;
            case "Vehicle":
                if (!await database.HrmVehicles.AsNoTracking().AnyAsync(vehicle => vehicle.Id == row.VehicleId && vehicle.IsActive, ct))
                    return Conflict<bool>("Xe đã ngừng hoạt động.");
                if (await database.HrmRequests.AsNoTracking().AnyAsync(entry => entry.VehicleId == row.VehicleId && entry.Status == "Approved" &&
                    (entry.StartDate < row.EndDate || entry.StartDate == row.EndDate && entry.StartTime < row.EndTime)
                    && (entry.EndDate > row.StartDate || entry.EndDate == row.StartDate && entry.EndTime > row.StartTime), ct))
                    return Conflict<bool>("Xe đã được đặt trong khung giờ này.");
                break;
            case "Correction":
                var employee = await database.HrmEmployees.AsNoTracking().Where(entry => entry.Id == row.EmployeeId)
                    .Select(entry => new { entry.BranchId }).SingleAsync(ct);
                var existing = await database.HrmPunches.AsNoTracking().Where(entry => entry.EmployeeId == row.EmployeeId && entry.WorkDate == row.StartDate)
                    .Select(entry => new { entry.Direction, entry.PunchedAtUtc }).ToListAsync(ct);
                var start = DateTime.SpecifyKind(row.StartDate.ToDateTime(row.StartTime!.Value) - VietnamOffset, DateTimeKind.Utc);
                var end = DateTime.SpecifyKind(row.EndDate.ToDateTime(row.EndTime!.Value) - VietnamOffset, DateTimeKind.Utc);
                if (existing.Any(entry => entry.Direction == "In" && entry.PunchedAtUtc > end || entry.Direction == "Out" && entry.PunchedAtUtc < start))
                    return Conflict<bool>("Giờ giải trình không khớp lượt chấm công đã có.");
                if (existing.All(entry => entry.Direction != "In")) AddCorrection("In", start);
                if (existing.All(entry => entry.Direction != "Out")) AddCorrection("Out", end);
                void AddCorrection(string direction, DateTime instant) => database.HrmPunches.Add(new HrmPunch
                {
                    EmployeeId = row.EmployeeId, BranchId = employee.BranchId, WorkDate = row.StartDate, PunchedAtUtc = instant,
                    RequestId = Guid.NewGuid(), Direction = direction, Source = "Correction", RecordedByUserId = actor.UserId!.Value
                });
                break;
        }
        return Result.Success(true);
    }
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
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == id && !row.IsDemo, ct)) return Missing<bool>();
        var row = await database.HrmLeaveBalances.SingleOrDefaultAsync(entry => entry.EmployeeId == id && entry.Year == input.Year, ct);
        if ((row?.Revision ?? 0) != input.ExpectedRevision) return Stale<bool>();
        if (input.EntitledDays < (row?.UsedDays ?? 0)) return Conflict<bool>("Quỹ phép mới thấp hơn số ngày đã dùng.");
        if (row is null)
        {
            row = new HrmLeaveBalance { EmployeeId = id, Year = input.Year, EntitledDays = input.EntitledDays };
            database.HrmLeaveBalances.Add(row);
        }
        else { row.EntitledDays = input.EntitledDays; row.Revision++; }
        return Result.Success(true);
    }, ct);

    private Task<int> LeaveDaysAsync(Guid employeeId, DateOnly start, DateOnly end, CancellationToken ct) =>
        database.HrmShiftAssignments.AsNoTracking().CountAsync(row => row.EmployeeId == employeeId && row.WorkDate >= start && row.WorkDate <= end
            && !database.HrmHolidays.Any(holiday => holiday.HolidayDate == row.WorkDate), ct);

    private static bool AffectsAttendance(string kind) => kind is "Leave" or "Trip" or "Overtime" or "Correction";
    #endregion
}
