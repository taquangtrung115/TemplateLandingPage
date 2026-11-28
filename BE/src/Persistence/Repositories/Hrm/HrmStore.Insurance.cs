namespace OnePortal.Persistence.Repositories.Hrm;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Domain.Entities.Hrm;

public sealed partial class HrmStore
{
    #region Rules
    public async Task<Result<IReadOnlyList<StatutoryRuleView>>> ListRulesAsync(CancellationToken ct)
    {
        if (!CanAccess(Access.Admin)) return Denied<IReadOnlyList<StatutoryRuleView>>();
        var rows = await database.HrmStatutoryRules.AsNoTracking().OrderByDescending(row => row.EffectiveFrom).Take(120).ToListAsync(ct);
        return Result.Success<IReadOnlyList<StatutoryRuleView>>(rows.Select(row => new StatutoryRuleView(row.Id, row.Name, row.EffectiveFrom,
            row.ReferenceWage, row.MinWage1, row.MinWage2, row.MinWage3, row.MinWage4, row.PersonalDeduction, row.DependentDeduction,
            row.FlatTaxThreshold, row.EmployeeSocialRate, row.EmployeeHealthRate, row.EmployeeUnemploymentRate, row.EmployerSocialRate,
            row.EmployerHealthRate, row.EmployerUnemploymentRate, row.UnionRate, ReadBrackets(row), row.Revision)).ToArray());
    }

    public Task<Result<Guid>> SaveRuleAsync(Guid id, StatutoryRuleInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var amounts = new[] { input.ReferenceWage, input.MinWage1, input.MinWage2, input.MinWage3, input.MinWage4,
            input.PersonalDeduction, input.DependentDeduction, input.FlatTaxThreshold };
        var rates = new[] { input.EmployeeSocialRate, input.EmployeeHealthRate, input.EmployeeUnemploymentRate,
            input.EmployerSocialRate, input.EmployerHealthRate, input.EmployerUnemploymentRate, input.UnionRate };
        if (!Required(input.Name, 160) || !ValidDate(input.EffectiveFrom) || amounts.Any(value => !Money(value) || value <= 0)
            || rates.Any(rate => rate < 0 || rate > 1 || decimal.Round(rate, 5) != rate) || !ValidBrackets(input.Brackets))
            return Invalid<Guid>("Kiểm tra mức tham chiếu, tiền lương vùng, tỷ lệ và các ngưỡng thuế tăng dần.");
        var row = id == Guid.Empty ? new HrmStatutoryRule() : await database.HrmStatutoryRules.SingleOrDefaultAsync(rule => rule.Id == id, ct);
        if (row is null) return Missing<Guid>();
        if (id != Guid.Empty && row.Revision != input.ExpectedRevision) return Stale<Guid>();
        if (id != Guid.Empty && await database.HrmPayrollPeriods.AsNoTracking().AnyAsync(period => period.StatutoryRuleId == id, ct))
            return Conflict<Guid>("Tham số đã được dùng trong kỳ lương. Hãy tạo phiên bản mới theo ngày hiệu lực.");

        row.Name = Clean(input.Name);
        row.EffectiveFrom = input.EffectiveFrom;
        row.ReferenceWage = input.ReferenceWage;
        row.MinWage1 = input.MinWage1;
        row.MinWage2 = input.MinWage2;
        row.MinWage3 = input.MinWage3;
        row.MinWage4 = input.MinWage4;
        row.PersonalDeduction = input.PersonalDeduction;
        row.DependentDeduction = input.DependentDeduction;
        row.FlatTaxThreshold = input.FlatTaxThreshold;
        row.EmployeeSocialRate = input.EmployeeSocialRate;
        row.EmployeeHealthRate = input.EmployeeHealthRate;
        row.EmployeeUnemploymentRate = input.EmployeeUnemploymentRate;
        row.EmployerSocialRate = input.EmployerSocialRate;
        row.EmployerHealthRate = input.EmployerHealthRate;
        row.EmployerUnemploymentRate = input.EmployerUnemploymentRate;
        row.UnionRate = input.UnionRate;
        row.PitBrackets = JsonSerializer.Serialize(input.Brackets);
        if (id == Guid.Empty) database.HrmStatutoryRules.Add(row);
        else row.Revision++;
        return Result.Success(row.Id);
    }, ct);

    private static IReadOnlyList<TaxBracket> ReadBrackets(HrmStatutoryRule row) =>
        JsonSerializer.Deserialize<TaxBracket[]>(row.PitBrackets) ?? [];

    private static bool ValidBrackets(IReadOnlyList<TaxBracket>? brackets)
    {
        if (brackets is not { Count: > 0 and <= 15 } || brackets.Any(row => row is null) || brackets[^1].Upper is not null) return false;
        decimal previous = 0;
        foreach (var row in brackets)
        {
            if (row.Rate < 0 || row.Rate > 1) return false;
            if (row.Upper is null) return ReferenceEquals(row, brackets[^1]);
            if (row.Upper <= previous || !Money(row.Upper.Value)) return false;
            previous = row.Upper.Value;
        }
        return false;
    }
    #endregion

    #region Employee profiles
    public async Task<Result<IReadOnlyList<InsuranceProfileView>>> ListInsuranceProfilesAsync(bool self, int? page, CancellationToken ct)
    {
        if (!CanAccess(self ? Access.Employee : Access.Admin)) return Denied<IReadOnlyList<InsuranceProfileView>>();
        var people = self ? SelfEmployees() : database.HrmEmployees.AsNoTracking().Where(row => !row.IsDemo);
        var query = from employee in people
                    join profile in database.HrmInsuranceProfiles.AsNoTracking() on employee.Id equals profile.EmployeeId into profiles
                    from profile in profiles.DefaultIfEmpty()
                    orderby employee.EmployeeCode, employee.Id
                    select new InsuranceProfileView(employee.Id, employee.FullName, profile == null ? "" : profile.SocialInsuranceCode,
                        profile == null ? "" : profile.HealthCardNumber, profile == null ? "" : profile.MedicalFacility,
                        profile == null ? "NotEnrolled" : profile.Status, profile == null ? 0 : profile.Revision);
        return Result.Success<IReadOnlyList<InsuranceProfileView>>(await query.Skip(Offset(page)).Take(Rows).ToListAsync(ct));
    }

    public Task<Result<bool>> SaveInsuranceProfileAsync(Guid id, InsuranceProfileInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Fits(input.SocialInsuranceCode, 80) || !Fits(input.HealthCardNumber, 80) || !Fits(input.MedicalFacility, 160)
            || input.Status is not ("NotEnrolled" or "Participating" or "Suspended" or "Stopped"))
            return Invalid<bool>("Kiểm tra thông tin hồ sơ và trạng thái bảo hiểm.");
        if (!await database.HrmEmployees.AsNoTracking().AnyAsync(row => row.Id == id && !row.IsDemo, ct)) return Missing<bool>();
        var row = await database.HrmInsuranceProfiles.SingleOrDefaultAsync(profile => profile.EmployeeId == id, ct);
        if ((row?.Revision ?? 0) != input.ExpectedRevision) return Stale<bool>();
        if (row is null)
        {
            row = new HrmInsuranceProfile { EmployeeId = id };
            database.HrmInsuranceProfiles.Add(row);
        }
        else row.Revision++;
        row.SocialInsuranceCode = Clean(input.SocialInsuranceCode);
        row.HealthCardNumber = Clean(input.HealthCardNumber);
        row.MedicalFacility = Clean(input.MedicalFacility);
        row.Status = input.Status;
        return Result.Success(true);
    }, ct);
    #endregion
}
