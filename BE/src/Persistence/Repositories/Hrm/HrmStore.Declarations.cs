namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Declarations
    public async Task<Result<IReadOnlyList<InsuranceDeclarationView>>> ListInsuranceDeclarationsAsync(int? year, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<InsuranceDeclarationView>>();
        var target = year ?? Today.Year;
        if (target is < 1900 or > 2100) return Invalid<IReadOnlyList<InsuranceDeclarationView>>("Năm không hợp lệ.");
        var firstDate = new DateOnly(target, 1, 1);
        var through = firstDate.AddYears(1);
        var query = from row in database.HrmInsuranceDeclarations.AsNoTracking()
                    join employee in database.HrmEmployees.AsNoTracking() on row.EmployeeId equals employee.Id
                    where row.EffectiveDate >= firstDate && row.EffectiveDate < through
                    orderby row.EffectiveDate descending, employee.EmployeeCode, row.Id
                    select new InsuranceDeclarationView(row.Id, row.EmployeeId, employee.EmployeeCode, employee.FullName, row.EffectiveDate,
                        row.Action, row.OldSalary, row.NewSalary, row.Reason, row.Status, row.SubmittedAtUtc, row.ResolvedAtUtc, row.Revision);
        return Result.Success<IReadOnlyList<InsuranceDeclarationView>>(await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
    }

    public Task<Result<Guid>> SaveDeclarationAsync(Guid id, InsuranceDeclarationInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!ValidDate(input.EffectiveDate) || input.Action is not ("IncreaseNew" or "IncreaseReturn" or "DecreaseResign" or "DecreaseMaternity"
            or "DecreaseUnpaid14Days" or "SalaryAdjustment") || !Money(input.OldSalary) || !Money(input.NewSalary) || !Required(input.Reason, 1000)
            || input.Action.StartsWith("Decrease", StringComparison.Ordinal) && input.NewSalary != 0
            || input.Action == "SalaryAdjustment" && (input.OldSalary == input.NewSalary || input.OldSalary <= 0 || input.NewSalary <= 0)
            || input.Action.StartsWith("Increase", StringComparison.Ordinal) && input.NewSalary <= 0)
            return Invalid<Guid>("Kiểm tra nội dung biến động, ngày hiệu lực và mức lương.");
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == input.EmployeeId && !row.IsDemo, ct))
            return Invalid<Guid>("Nhân viên không thuộc workspace.");
        var row = id == Guid.Empty ? new HrmInsuranceDeclaration() : await database.HrmInsuranceDeclarations.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && (row.Revision != input.ExpectedRevision || row.Status != "Draft")) return Stale<Guid>();

        row.EmployeeId = input.EmployeeId;
        row.EffectiveDate = input.EffectiveDate;
        row.Action = input.Action;
        row.OldSalary = input.OldSalary;
        row.NewSalary = input.NewSalary;
        row.Reason = Clean(input.Reason);
        row.UpdatedByUserId = actor.UserId!.Value;
        if (id == Guid.Empty) database.HrmInsuranceDeclarations.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    public Task<Result<bool>> UpdateDeclarationStatusAsync(Guid id, DeclarationStatusInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var row = await database.HrmInsuranceDeclarations.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<bool>();
        if (row.Revision != input.ExpectedRevision) return Stale<bool>();
        if (row.Status == "Draft" && input.Status == "Submitted") row.SubmittedAtUtc = Now;
        else if (row.Status == "Submitted" && input.Status is "Accepted" or "Rejected") row.ResolvedAtUtc = Now;
        else if (row.Status == "Rejected" && input.Status == "Draft")
        {
            row.SubmittedAtUtc = null;
            row.ResolvedAtUtc = null;
        }
        else return Conflict<bool>("Trạng thái biến động không hợp lệ.");
        row.Status = input.Status;
        row.UpdatedByUserId = actor.UserId!.Value;
        row.Revision++;
        return Result.Success(true);
    }, ct);

    public Task<Result<int>> SuggestInsuranceDeclarationsAsync(Guid id, CancellationToken ct) => WriteAsync(async () =>
    {
        var period = await database.HrmAttendancePeriods.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id && row.Status == "Locked", ct);
        if (period is null) return Missing<int>("Chọn kỳ công đã chốt.");
        var pending = await (from sheet in database.HrmTimesheets.AsNoTracking()
                             join profile in database.HrmInsuranceProfiles.AsNoTracking() on sheet.EmployeeId equals profile.EmployeeId
                             where sheet.PeriodId == period.Id && sheet.UnpaidDays >= 14 && profile.Status == "Participating"
                                && !database.HrmInsuranceDeclarations.Any(row => row.EmployeeId == sheet.EmployeeId && row.EffectiveDate == period.StartDate
                                    && row.Action == "DecreaseUnpaid14Days")
                             select new { sheet.EmployeeId, sheet.UnpaidDays }).ToListAsync(ct);
        foreach (var row in pending)
            database.HrmInsuranceDeclarations.Add(new HrmInsuranceDeclaration { EmployeeId = row.EmployeeId, EffectiveDate = period.StartDate,
                Action = "DecreaseUnpaid14Days", Reason = "Kỳ công có từ 14 ngày làm việc không hưởng lương; cần đối chiếu trước khi báo giảm.",
                UpdatedByUserId = actor.UserId!.Value });
        return Result.Success(pending.Count);
    }, ct);
    #endregion
}
