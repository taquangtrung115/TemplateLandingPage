namespace OnePortal.Tests.Hrm.Unit.Application.Services.Calculators;

using OnePortal.Application.Services.Hrm;
using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Domain.Entities.Hrm;
using Xunit;

public sealed class HrmCalculatorTests
{
    private static readonly HrmStatutoryRule Rule = new()
    {
        ReferenceWage = 2_530_000, MinWage1 = 5_310_000, MinWage2 = 4_730_000, MinWage3 = 4_140_000, MinWage4 = 3_700_000,
        PersonalDeduction = 15_500_000, DependentDeduction = 6_200_000, FlatTaxThreshold = 5_000_000,
        EmployeeSocialRate = .08m, EmployeeHealthRate = .015m, EmployeeUnemploymentRate = .01m,
        EmployerSocialRate = .175m, EmployerHealthRate = .03m, EmployerUnemploymentRate = .01m, UnionRate = .02m
    };
    private static readonly TaxBracket[] Brackets =
    [new(10_000_000, .05m), new(30_000_000, .10m), new(60_000_000, .20m), new(100_000_000, .30m), new(null, .35m)];

    [Fact]
    public void OvernightPayStaysPositiveAndUsesTheHolidayAfterMidnight()
    {
        var start = new TimeOnly(23, 0);
        var end = new TimeOnly(1, 0);
        var hours = HrmPayrollCalculator.WeightedOvertimeHours(start, end, false, false, false);
        Assert.Equal(4m, hours);
        Assert.Equal(2m, HrmPayrollCalculator.WeightedOvertimeHours(start, TimeOnly.MinValue, false, false, false));
        Assert.Equal(5.9m, HrmPayrollCalculator.WeightedOvertimeHours(start, end, false, false, false, true, false));
        var pay = HrmPayrollCalculator.Calculate(Rule, Brackets, Input() with
            { BaseSalary = 17600000, StandardDays = 22, PaidDays = 22, OvertimeHours = 2 }, hours);
        Assert.Equal(400000m, pay.OvertimePay);
        Assert.Equal(18000000m, pay.Gross);
    }

    [Fact]
    public void PayrollProratesBasePayAndExemptsTheExtraOvertimeRate()
    {
        var value = HrmPayrollCalculator.Calculate(Rule, Brackets, Input() with { BaseSalary = 35_200_000, PaidDays = 20, OvertimeHours = 8 });
        Assert.Equal(34_400_000, value.Gross);
        Assert.Equal(2_400_000, value.OvertimePay);
        Assert.Equal(800_000, value.OvertimeExempt);
        Assert.Equal(9_800_000, value.AssessableIncome);
        Assert.Equal(490_000, value.Tax);
        Assert.Equal(31_810_000, value.Net);
    }

    [Fact]
    public void FlatWithholdingUsesTheEffectiveThreshold()
    {
        var values = Input() with { TaxMethod = "Flat10", BaseSalary = 5_000_000, InsuranceSalary = 0 };
        Assert.Equal(500_000, HrmPayrollCalculator.Calculate(Rule, Brackets, values).Tax);
        Assert.Equal(0, HrmPayrollCalculator.Calculate(Rule, Brackets, values with { BaseSalary = 4_999_999 }).Tax);
    }

    [Fact]
    public void InsuranceUsesSeparateCapsAndHandlesSicknessAndMaternity()
    {
        var value = HrmInsuranceCalculator.Calculate(Rule, 160_000_000, 1, false);
        Assert.Equal(50_600_000, value.Base);
        Assert.Equal(4_048_000, value.Social);
        Assert.Equal(759_000, value.Health);
        Assert.Equal(1_062_000, value.Unemployment);
        Assert.Equal(1_012_000, value.Union);
        Assert.Equal(0, HrmInsuranceCalculator.Calculate(Rule, 160_000_000, 1, true).Base);
        Assert.Equal(375_000, HrmInsuranceCalculator.Sickness(24_000_000, .5m));
        Assert.Equal(144_000_000, HrmInsuranceCalculator.Maternity(24_000_000, 1));
        Assert.Equal(5_060_000, HrmInsuranceCalculator.ChildbirthLumpSum(2_530_000, 1));
        Assert.Equal(759_000, HrmInsuranceCalculator.Recovery(2_530_000, 1));
    }

    [Fact]
    public void AttendanceHandlesOvernightAndOvertimeLimits()
    {
        var day = new DateOnly(2026, 11, 28);
        var (start, end) = HrmAttendanceCalculator.ShiftWindow(day, new TimeOnly(22, 0), new TimeOnly(6, 0));
        Assert.Equal(day.AddDays(1), DateOnly.FromDateTime(end));
        Assert.Equal(1m, HrmAttendanceCalculator.PaidDays(start.AddMinutes(5), end.AddMinutes(-5), start, end, 45, 5));
        Assert.InRange(HrmAttendanceCalculator.DistanceMeters(10.0, 106.0, 10.001, 106.0), 110, 112);
        Assert.True(HrmAttendanceCalculator.IsWithinOvertimeLimit(1, 39, 199));
        Assert.False(HrmAttendanceCalculator.IsWithinOvertimeLimit(2, 39, 199));
        Assert.Equal(3.6m, HrmPayrollCalculator.WeightedOvertimeHours(new TimeOnly(21, 0), new TimeOnly(23, 0), false, false, true));
        Assert.Equal(6.9m, HrmPayrollCalculator.WeightedOvertimeHours(new TimeOnly(21, 0), new TimeOnly(23, 0), true, false, true));
    }

    private static PayEstimateInput Input() =>
        new(new DateOnly(2026, 11, 28), 30_000_000, 20_000_000, 22, 22, 1, 1, "Progressive", 0, 0, 1.5m);
}
