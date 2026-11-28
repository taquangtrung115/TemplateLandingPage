namespace OnePortal.Persistence.Initialization;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Domain.Entities.Hrm;
using OnePortal.Domain.Entities.Tenancy;

public sealed class HrmFoundationSeed : ITenantSeedStep
{
    public string AppKey => TenantDefaults.HrmKey;
    public string Key => "foundation";
    public int Version => 1;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (await context.HrmBranches.AsNoTracking().AnyAsync(cancellationToken)) return;
        context.HrmBranches.AddRange(
            new HrmBranch { Code = "HCM", Name = "Trụ sở TP. Hồ Chí Minh", InsuranceRegion = 1 },
            new HrmBranch { Code = "DNG", Name = "Chi nhánh Đà Nẵng", InsuranceRegion = 2 });
        context.HrmDepartments.AddRange(
            new HrmDepartment { Code = "BDG", Name = "Ban giám đốc" },
            new HrmDepartment { Code = "KTSP", Name = "Kỹ thuật & Sản phẩm" },
            new HrmDepartment { Code = "KD", Name = "Kinh doanh & Tăng trưởng" },
            new HrmDepartment { Code = "HCNS", Name = "Nhân sự & Hành chính" },
            new HrmDepartment { Code = "TCKT", Name = "Tài chính & Kế toán" });
        context.HrmPositions.AddRange(
            new HrmPosition { Code = "QL", Name = "Quản lý" },
            new HrmPosition { Code = "CV", Name = "Chuyên viên" },
            new HrmPosition { Code = "NV", Name = "Nhân viên" });
        context.HrmShiftDefinitions.AddRange(
            Shift("HC", "Hành chính", 8, 0, 17, 30, 90),
            Shift("CA1", "Ca sáng", 6, 0, 14, 0, 30),
            Shift("CA2", "Ca chiều", 14, 0, 22, 0, 30),
            Shift("CA3", "Ca đêm", 22, 0, 6, 0, 45),
            Shift("FLEX", "Ca linh hoạt", 9, 0, 18, 30, 90));

        var priorBrackets = new TaxBracket[] { new(5_000_000, .05m), new(10_000_000, .10m), new(18_000_000, .15m),
            new(32_000_000, .20m), new(52_000_000, .25m), new(80_000_000, .30m), new(null, .35m) };
        var brackets = new TaxBracket[] { new(10_000_000, .05m), new(30_000_000, .10m), new(60_000_000, .20m),
            new(100_000_000, .30m), new(null, .35m) };
        context.HrmStatutoryRules.AddRange(
            Rule(new DateOnly(2025, 7, 1), 2_340_000, 4_960_000, 4_410_000, 3_860_000, 3_450_000, 11_000_000, 4_400_000, 2_000_000, priorBrackets),
            Rule(new DateOnly(2026, 1, 1), 2_340_000, 5_310_000, 4_730_000, 4_140_000, 3_700_000, 15_500_000, 6_200_000, 2_000_000, brackets),
            Rule(new DateOnly(2026, 7, 1), 2_530_000, 5_310_000, 4_730_000, 4_140_000, 3_700_000, 15_500_000, 6_200_000, 5_000_000, brackets));
    }

    private static HrmShiftDefinition Shift(string code, string name, int start, int startMinute, int end, int endMinute, int breakMinutes) =>
        new() { Code = code, Name = name, StartTime = new TimeOnly(start, startMinute), EndTime = new TimeOnly(end, endMinute),
            BreakMinutes = breakMinutes, GraceMinutes = 5 };

    private static HrmStatutoryRule Rule(DateOnly date, decimal reference, decimal wage1, decimal wage2, decimal wage3, decimal wage4,
        decimal deduction, decimal dependent, decimal flatThreshold, TaxBracket[] brackets) => new()
    {
        Name = $"Việt Nam · {date:MM/yyyy}", EffectiveFrom = date, ReferenceWage = reference, MinWage1 = wage1, MinWage2 = wage2,
        MinWage3 = wage3, MinWage4 = wage4, PersonalDeduction = deduction, DependentDeduction = dependent, FlatTaxThreshold = flatThreshold,
        EmployeeSocialRate = .08m, EmployeeHealthRate = .015m, EmployeeUnemploymentRate = .01m,
        EmployerSocialRate = .175m, EmployerHealthRate = .03m, EmployerUnemploymentRate = .01m, UnionRate = .02m,
        PitBrackets = JsonSerializer.Serialize(brackets)
    };
}
