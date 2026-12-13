namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Read-only queries
    public async Task<Result<IReadOnlyList<PayrollPeriodView>>> ListPayrollPeriodsAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<PayrollPeriodView>>();
        return Result.Success<IReadOnlyList<PayrollPeriodView>>(await database.HrmPayrollPeriods.AsNoTracking()
            .OrderByDescending(row => row.PayDate).ThenBy(row => row.Id).Take(120)
            .Select(row => new PayrollPeriodView(row.Id, row.AttendancePeriodId, row.StatutoryRuleId, row.PayDate, row.Status, row.Revision,
                (row.Status != "Calculated" && row.Status != "Approved") ? null
                : !database.HrmAttendancePeriods.Any(a => a.Id == row.AttendancePeriodId && a.Status == "Locked") ? "Kỳ công chưa chốt"
                : !database.HrmPayslips.Any(s => s.PeriodId == row.Id) ? "Chưa có phiếu lương"
                : database.HrmPayslips.Any(s => s.PeriodId == row.Id &&
                    database.HrmEmployees.Any(e => e.Id == s.EmployeeId && e.IsDemo)) ? "Có phiếu lương demo"
                : null)).ToListAsync(ct));
    }

    public async Task<Result<IReadOnlyList<PayslipView>>> ListPayslipsAsync(Guid? periodId, Guid? id, bool self, int? page, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<PayslipView>>();
        var employees = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking();
        var query = from row in database.HrmPayslips.AsNoTracking()
                    join period in database.HrmPayrollPeriods.AsNoTracking() on row.PeriodId equals period.Id
                    join employee in employees on row.EmployeeId equals employee.Id
                    where (!periodId.HasValue || row.PeriodId == periodId) && (!id.HasValue || row.Id == id)
                        && (!self || period.Status == "Approved" || period.Status == "Paid" || period.Status == "Locked")
                    orderby period.PayDate descending, row.EmployeeCode, row.Id
                    select new PayslipView(row.Id, row.PeriodId, period.PayDate, row.EmployeeCode, row.EmployeeName, row.StandardDays,
                        row.PaidDays, row.BaseSalary, row.OvertimePay, row.OvertimeExempt, row.Gross, row.InsuranceBase, row.EmployeeInsurance,
                        row.EmployerInsurance, row.UnionFee, row.Tax, row.Net, row.EmployerCost, row.WelfarePay);
        var rows = await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct);
        return id.HasValue && rows.Count == 0 ? Missing<IReadOnlyList<PayslipView>>() : Result.Success<IReadOnlyList<PayslipView>>(rows);
    }

    public async Task<Result<PayEstimateView>> EstimatePayAsync(PayEstimateInput input, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<PayEstimateView>();
        if (!ValidDate(input.PayDate) || !Money(input.BaseSalary) || !Money(input.InsuranceSalary)
            || input.StandardDays is <= 0 or > 31 || input.PaidDays < 0 || input.UnpaidDays < 0
            || input.PaidDays + input.UnpaidDays > input.StandardDays || input.Region is < 1 or > 4 || input.Dependents is < 0 or > 50
            || input.TaxMethod is not ("Progressive" or "Flat10" or "NonResident") || input.OvertimeHours is < 0 or > 40
            || input.OvertimeMultiplier is < 1 or > 4)
            return Invalid<PayEstimateView>("Kiểm tra ngày trả lương, mức lương, công, vùng và thông số tăng ca.");
        var rule = await EffectiveRuleAsync(input.PayDate, ct);
        return rule is null ? Missing<PayEstimateView>("Chưa có tham số hiệu lực tại ngày trả lương.")
            : Result.Success(HrmPayrollCalculator.Calculate(rule, ReadBrackets(rule), input));
    }
    #endregion

    #region Draft and release
    public Task<Result<Guid>> CalculatePayrollAsync(PayrollInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!ValidDate(input.PayDate)) return Invalid<Guid>("Ngày trả lương không hợp lệ.");
        var attendance = await database.HrmAttendancePeriods.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.AttendancePeriodId && row.Status == "Locked", ct);
        if (attendance is null) return Conflict<Guid>("Chọn kỳ công đã chốt.");
        if (input.PayDate <= attendance.EndDate) return Invalid<Guid>("Ngày trả lương phải sau ngày cuối kỳ công.");
        var existing = await database.HrmPayrollPeriods.SingleOrDefaultAsync(row => row.AttendancePeriodId == attendance.Id, ct);
        if (existing is { Status: not ("Draft" or "Calculated") }) return Conflict<Guid>("Kỳ lương đã duyệt.");
        var rule = await EffectiveRuleAsync(input.PayDate, ct);
        if (rule is null) return Missing<Guid>("Chưa có tham số hiệu lực tại ngày trả lương.");

        var people = await (from sheet in database.HrmTimesheets.AsNoTracking()
                            join employee in database.HrmEmployees.AsNoTracking() on sheet.EmployeeId equals employee.Id
                            join branch in database.HrmBranches.AsNoTracking() on employee.BranchId equals branch.Id
                            join profile in database.HrmInsuranceProfiles.AsNoTracking() on employee.Id equals profile.EmployeeId into profiles
                            from profile in profiles.DefaultIfEmpty()
                            where sheet.PeriodId == attendance.Id && !employee.IsDemo
                            select new { Employee = employee, Sheet = sheet, branch.InsuranceRegion, InsuranceStatus = profile == null ? "NotEnrolled" : profile.Status }).ToListAsync(ct);
        if (people.Count == 0) return Conflict<Guid>("Kỳ công chưa có bảng công nhân viên.");
        var ids = people.Select(row => row.Employee.Id).ToArray();
        var contracts = (await database.HrmLaborContracts.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId) && row.Status == "Active"
            && row.EffectiveFrom <= attendance.EndDate && (row.EffectiveTo == null || row.EffectiveTo >= attendance.StartDate))
            .ToListAsync(ct)).ToLookup(row => row.EmployeeId);
        var contractIds = contracts.SelectMany(group => group).Select(row => row.Id).ToArray();
        var addendums = (await database.HrmContractAddendums.AsNoTracking().Where(row => Enumerable.Contains(contractIds, row.ContractId)
            && row.EffectiveFrom <= attendance.EndDate).OrderByDescending(row => row.EffectiveFrom).ToListAsync(ct)).ToLookup(row => row.ContractId);
        var dependents = await database.HrmEmployeeDependents.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId) && row.IsApprovedForTax
            && row.EffectiveFrom <= attendance.EndDate && (row.EffectiveTo == null || row.EffectiveTo >= attendance.StartDate))
            .GroupBy(row => row.EmployeeId).ToDictionaryAsync(group => group.Key, group => group.Count(), ct);
        var holidays = (await database.HrmHolidays.AsNoTracking().Where(row => row.HolidayDate >= attendance.StartDate && row.HolidayDate <= attendance.EndDate.AddDays(1))
            .Select(row => row.HolidayDate).ToListAsync(ct)).ToHashSet();
        var overtime = (await database.HrmRequests.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId) && row.Kind == "Overtime"
            && row.Status == "Approved" && row.StartDate >= attendance.StartDate && row.StartDate <= attendance.EndDate)
            .Select(row => new { row.EmployeeId, row.StartDate, row.EndDate, row.StartTime, row.EndTime }).ToListAsync(ct)).ToLookup(row => row.EmployeeId);
        var shifts = (await (from row in database.HrmShiftAssignments.AsNoTracking()
                             join definition in database.HrmShiftDefinitions.AsNoTracking() on row.ShiftId equals definition.Id
                             where Enumerable.Contains(ids, row.EmployeeId) && row.WorkDate >= attendance.StartDate && row.WorkDate <= attendance.EndDate.AddDays(1)
                             select new { row.EmployeeId, row.WorkDate, definition.StartTime, definition.EndTime, definition.BreakMinutes }).ToListAsync(ct))
            .ToLookup(row => row.EmployeeId);
        var welfare = (await database.HrmRequests.AsNoTracking().Where(row => Enumerable.Contains(ids, row.EmployeeId)
            && row.Kind == "Welfare" && row.Status == "Approved" && row.PayoutMode == "Payroll"
            && row.StartDate >= attendance.StartDate && row.StartDate <= attendance.EndDate)
            .Select(row => new { row.EmployeeId, row.IsTaxExempt, row.ApprovedAmount }).ToListAsync(ct)).ToLookup(row => row.EmployeeId);

        var period = existing ?? new HrmPayrollPeriod { AttendancePeriodId = attendance.Id };
        var brackets = ReadBrackets(rule);
        var slips = existing is null ? new Dictionary<Guid, HrmPayslip>() :
            await database.HrmPayslips.Where(row => row.PeriodId == existing.Id).ToDictionaryAsync(row => row.EmployeeId, ct);
        foreach (var row in people)
        {
            var employee = row.Employee;
            var activeContracts = contracts[employee.Id].ToArray();
            if (activeContracts.Length != 1 || activeContracts[0].EffectiveFrom > (employee.HireDate > attendance.StartDate ? employee.HireDate : attendance.StartDate)
                || activeContracts[0].EffectiveTo < attendance.EndDate)
                return Conflict<Guid>($"Nhân viên {employee.EmployeeCode} cần đối soát hợp đồng có hiệu lực trong kỳ.");
            var contract = activeContracts[0];
            var addendum = addendums[contract.Id].FirstOrDefault();
            if (addendum is not null && addendum.EffectiveFrom > attendance.StartDate && addendum.EffectiveFrom > contract.EffectiveFrom)
                return Conflict<Guid>($"Nhân viên {employee.EmployeeCode} có phụ lục đổi lương giữa kỳ cần đối soát.");
            var scheduled = shifts[employee.Id].ToDictionary(entry => entry.WorkDate);
            var overtimeRows = overtime[employee.Id].ToArray();
            if (overtimeRows.Any(entry => !entry.StartTime.HasValue || !entry.EndTime.HasValue))
                return Conflict<Guid>($"Nhân viên {employee.EmployeeCode} có giờ tăng ca chưa hợp lệ.");
            var dailyHours = scheduled.Values.Where(entry => entry.WorkDate <= attendance.EndDate).Select(entry => ((decimal)(entry.EndTime - entry.StartTime).TotalMinutes - entry.BreakMinutes) / 60m).Distinct().ToArray();
            if (row.Sheet.OvertimeHours > 0 && dailyHours.Length != 1)
                return Conflict<Guid>($"Nhân viên {employee.EmployeeCode} có ca nhiều độ dài và cần đối soát đơn giá tăng ca.");
            if (overtimeRows.Any(entry => entry.EndDate != entry.StartDate.AddDays(entry.EndTime < entry.StartTime ? 1 : 0)
                || entry.StartTime == entry.EndTime))
                return Conflict<Guid>($"Kiểm tra ngày và giờ tăng ca của {employee.EmployeeCode}.");
            var weighted = overtimeRows.Sum(entry => HrmPayrollCalculator.WeightedOvertimeHours(entry.StartTime!.Value, entry.EndTime!.Value,
                holidays.Contains(entry.StartDate), !scheduled.ContainsKey(entry.StartDate),
                overtimeRows.Any(day => day.StartDate == entry.StartDate && day.StartTime < new TimeOnly(22, 0)
                    && (day.EndDate > day.StartDate || day.EndTime > new TimeOnly(6, 0))
                    && (entry.EndDate > entry.StartDate || entry.EndTime > new TimeOnly(22, 0))),
                holidays.Contains(entry.EndDate), !scheduled.ContainsKey(entry.EndDate)));
            var salary = addendum?.BaseSalary ?? contract.BaseSalary;
            var insuranceSalary = row.InsuranceStatus is "Participating" or "Suspended"
                ? addendum?.InsuranceSalary ?? contract.InsuranceSalary : 0;
            var taxableWelfare = welfare[employee.Id].Where(item => !item.IsTaxExempt).Sum(item => item.ApprovedAmount ?? 0);
            var exemptWelfare = welfare[employee.Id].Where(item => item.IsTaxExempt).Sum(item => item.ApprovedAmount ?? 0);
            var estimate = HrmPayrollCalculator.Calculate(rule, brackets, new PayEstimateInput(input.PayDate, salary,
                insuranceSalary, attendance.StandardDays, row.Sheet.PaidDays,
                row.InsuranceRegion, dependents.GetValueOrDefault(employee.Id), contract.TaxMethod, row.Sheet.UnpaidDays,
                row.Sheet.OvertimeHours, 1), weighted, dailyHours.Length == 1 ? dailyHours[0] : 8, taxableWelfare, exemptWelfare,
                insuranceSuspended: row.InsuranceStatus == "Suspended");
            if (estimate.OvertimePay < 0 || estimate.Net < 0) return Conflict<Guid>($"Nhân viên {employee.EmployeeCode} có lương thực nhận âm cần đối soát.");

            if (!slips.Remove(employee.Id, out var slip))
            {
                slip = new HrmPayslip { PeriodId = period.Id, EmployeeId = employee.Id };
                database.HrmPayslips.Add(slip);
            }
            slip.EmployeeCode = employee.EmployeeCode;
            slip.EmployeeName = employee.FullName;
            slip.StandardDays = attendance.StandardDays;
            slip.PaidDays = row.Sheet.PaidDays;
            slip.BaseSalary = salary;
            slip.OvertimePay = estimate.OvertimePay;
            slip.OvertimeExempt = estimate.OvertimeExempt;
            slip.Gross = estimate.Gross;
            slip.InsuranceBase = estimate.InsuranceBase;
            slip.EmployeeInsurance = estimate.EmployeeSocial + estimate.EmployeeHealth + estimate.EmployeeUnemployment;
            slip.EmployeeSocial = estimate.EmployeeSocial;
            slip.EmployeeHealth = estimate.EmployeeHealth;
            slip.EmployeeUnemployment = estimate.EmployeeUnemployment;
            slip.IsInsuranceSuspended = estimate.InsuranceSuspended;
            slip.WelfarePay = taxableWelfare + exemptWelfare;
            slip.EmployerInsurance = estimate.EmployerInsurance;
            slip.UnionFee = estimate.UnionFee;
            slip.Tax = estimate.Tax;
            slip.Net = estimate.Net;
            slip.EmployerCost = estimate.EmployerCost;
        }
        database.HrmPayslips.RemoveRange(slips.Values);
        period.PayDate = input.PayDate;
        period.StatutoryRuleId = rule.Id;
        period.Status = "Calculated";
        if (existing is null) database.HrmPayrollPeriods.Add(period);
        else period.Revision++;
        return Result.Success(period.Id);
    }, ct);

    public Task<Result<bool>> SetPayrollStatusAsync(Guid id, PayrollStatusInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var row = await database.HrmPayrollPeriods.SingleOrDefaultAsync(period => period.Id == id, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        switch (row.Status, input.Action)
        {
            case ("Calculated", "approve"):
                if (!await database.HrmAttendancePeriods.AnyAsync(period => period.Id == row.AttendancePeriodId && period.Status == "Locked", ct))
                    return Conflict<bool>("Chỉ duyệt kỳ lương sau khi kỳ công đã chốt.");
                var slips = database.HrmPayslips.Where(slip => slip.PeriodId == row.Id);
                if (!await slips.AnyAsync(ct) || await slips.AnyAsync(slip =>
                    slip.OvertimePay < 0 || database.HrmEmployees.Any(employee => employee.Id == slip.EmployeeId && employee.IsDemo), ct))
                    return Conflict<bool>("Kỳ lương cần có phiếu lương nghiệp vụ và không chứa phiếu lương demo.");
                row.Status = "Approved";
                row.ApprovedAtUtc = Now;
                row.ApprovedByUserId = actor.UserId;
                break;
            case ("Approved", "mark-paid"):
                if (!await database.HrmAttendancePeriods.AnyAsync(period => period.Id == row.AttendancePeriodId && period.Status == "Locked", ct)
                    || await database.HrmPayslips.AnyAsync(slip => slip.PeriodId == row.Id &&
                        (slip.OvertimePay < 0 || database.HrmEmployees.Any(employee => employee.Id == slip.EmployeeId && employee.IsDemo)), ct))
                    return Conflict<bool>("Không thể ghi nhận đã chi cho kỳ công chưa chốt hoặc kỳ lương demo.");
                row.Status = "Paid";
                break;
            case ("Paid", "lock"): row.Status = "Locked"; break;
            default: return Conflict<bool>("Thao tác không phù hợp với trạng thái kỳ lương.");
        }
        row.Revision++;
        return Result.Success(true);
    }, ct);

    private Task<HrmStatutoryRule?> EffectiveRuleAsync(DateOnly day, CancellationToken ct) =>
        database.HrmStatutoryRules.AsNoTracking().Where(row => row.EffectiveFrom <= day).OrderByDescending(row => row.EffectiveFrom).FirstOrDefaultAsync(ct);
    #endregion
}
