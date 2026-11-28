namespace OnePortal.Persistence.Repositories.Hrm;

using Microsoft.EntityFrameworkCore;
using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Benefits catalog
    public async Task<Result<IReadOnlyList<BenefitPolicyView>>> ListBenefitPoliciesAsync(bool self, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<BenefitPolicyView>>();
        return Result.Success<IReadOnlyList<BenefitPolicyView>>(await database.HrmBenefitPolicies.AsNoTracking().Where(row => !self || row.IsActive)
            .OrderBy(row => row.Code).Take(250).Select(row => new BenefitPolicyView(row.Id, row.Code, row.Name, row.Amount, row.PayoutMode,
                row.IsTaxExempt, row.IsActive, row.Revision)).ToListAsync(ct));
    }

    public Task<Result<Guid>> SaveBenefitPolicyAsync(Guid id, BenefitPolicyInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Code, 80) || !Required(input.Name, 160) || !Money(input.Amount) || input.Amount <= 0
            || input.PayoutMode is not ("Cash" or "Payroll"))
            return Invalid<Guid>("Nhập mã chế độ, mức chi và cách chi trả.");
        var row = id == Guid.Empty ? new HrmBenefitPolicy() : await database.HrmBenefitPolicies.SingleOrDefaultAsync(entry => entry.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && input.ExpectedRevision != row.Revision) return Stale<Guid>();
        row.Code = Clean(input.Code).ToUpperInvariant();
        row.Name = Clean(input.Name);
        row.Amount = input.Amount;
        row.PayoutMode = input.PayoutMode;
        row.IsTaxExempt = input.IsTaxExempt;
        row.IsActive = input.IsActive;
        if (id == Guid.Empty) database.HrmBenefitPolicies.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);
    #endregion

    #region Welfare and insurance claims
    private static bool IsBenefitType(string? kind) => kind is
        "Sickness" or "Maternity" or "Recovery" or "RecoverySurgery" or "RecoveryLongTerm";

    private async Task<Result<bool>> ResolveBenefitAsync(HrmRequest row, ReviewRequestInput input, CancellationToken ct)
    {
        if (row.Kind == "Welfare")
        {
            var policy = await database.HrmBenefitPolicies.AsNoTracking().SingleOrDefaultAsync(entry => entry.Id == row.BenefitPolicyId && entry.IsActive, ct);
            if (policy is null) return Invalid<bool>("Chế độ phúc lợi đã ngừng hoạt động.");
            if (policy.PayoutMode == "Payroll" && await (from payroll in database.HrmPayrollPeriods.AsNoTracking()
                join attendance in database.HrmAttendancePeriods.AsNoTracking() on payroll.AttendancePeriodId equals attendance.Id
                where attendance.StartDate <= row.StartDate && attendance.EndDate >= row.StartDate
                select payroll.Id).AnyAsync(ct))
                return Conflict<bool>("Kỳ lương của khoản phúc lợi này đã được tính.");
            row.PayoutMode = policy.PayoutMode;
            row.IsTaxExempt = policy.IsTaxExempt;
            row.ApprovedAmount = policy.Amount;
            return Result.Success(true);
        }

        var rule = await EffectiveRuleAsync(row.StartDate, ct);
        if (rule is null) return Missing<bool>("Chưa có mức tham chiếu hiệu lực tại ngày đề nghị.");
        if (row.BenefitType is "Sickness" or "Maternity"
            && (input.InsuranceReferenceSalary is not decimal basis || !Money(basis) || basis <= 0 || basis > 20 * rule.ReferenceWage))
            return Invalid<bool>("Nhập mức lương đóng bảo hiểm đã đối chiếu trước khi duyệt.");
        switch (row.BenefitType)
        {
            case "Sickness":
                row.InsuranceReferenceSalary = input.InsuranceReferenceSalary;
                row.ApprovedAmount = HrmInsuranceCalculator.Sickness(input.InsuranceReferenceSalary!.Value, row.Quantity);
                break;
            case "Maternity":
                if (input.ChildCount is not (>= 1 and <= 5)) return Invalid<bool>("Nhập số con khi sinh.");
                row.InsuranceReferenceSalary = input.InsuranceReferenceSalary;
                row.ChildCount = input.ChildCount;
                row.ApprovedAmount = HrmInsuranceCalculator.Maternity(input.InsuranceReferenceSalary!.Value, input.ChildCount.Value)
                    + HrmInsuranceCalculator.ChildbirthLumpSum(rule.ReferenceWage, input.ChildCount.Value);
                break;
            case "Recovery":
            case "RecoverySurgery":
            case "RecoveryLongTerm":
                var maximum = row.BenefitType switch { "RecoverySurgery" => 7, "RecoveryLongTerm" => 10, _ => 5 };
                if (row.Quantity > maximum) return Invalid<bool>($"Số ngày dưỡng sức của chế độ này tối đa {maximum}.");
                row.ApprovedAmount = HrmInsuranceCalculator.Recovery(rule.ReferenceWage, row.Quantity);
                break;
            default:
                return Invalid<bool>("Chọn chế độ bảo hiểm hợp lệ.");
        }
        row.PayoutMode = "Agency";
        return Result.Success(true);
    }

    public async Task<Result<IReadOnlyList<InsuranceContributionView>>> ListInsuranceContributionsAsync(Guid periodId, int? page, CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<InsuranceContributionView>>();
        return Result.Success<IReadOnlyList<InsuranceContributionView>>(await database.HrmPayslips.AsNoTracking().Where(row => row.PeriodId == periodId)
            .OrderBy(row => row.EmployeeCode).ThenBy(row => row.Id).Skip(Offset(page)).Take(Rows)
            .Select(row => new InsuranceContributionView(row.Id, row.EmployeeCode, row.EmployeeName, row.InsuranceBase, row.EmployeeSocial,
                row.EmployeeHealth, row.EmployeeUnemployment, row.EmployerInsurance, row.UnionFee, row.IsInsuranceSuspended)).ToListAsync(ct));
    }
    #endregion
}
