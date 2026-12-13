namespace OnePortal.Application.Services.Hrm;

using OnePortal.Contract.Services.V1.Hrm.Insurance;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Domain.Entities.Hrm;
using static OnePortal.Application.Services.Hrm.HrmInsuranceCalculator;

public static class HrmPayrollCalculator
{
    public static PayEstimateView Calculate(HrmStatutoryRule rule, IReadOnlyList<TaxBracket> brackets, PayEstimateInput input,
        decimal? weightedOvertimeHours = null, decimal dailyHours = 8, decimal taxableAllowance = 0, decimal exemptAllowance = 0,
        bool insuranceSuspended = false)
    {
        var prorated = Round(input.BaseSalary * input.PaidDays / input.StandardDays);
        var hourly = input.BaseSalary / (input.StandardDays * dailyHours);
        var overtime = Round(hourly * (weightedOvertimeHours ?? input.OvertimeHours * input.OvertimeMultiplier));
        var exempt = Math.Max(0, overtime - Round(hourly * input.OvertimeHours));
        var gross = prorated + overtime + taxableAllowance + exemptAllowance;
        var suspended = insuranceSuspended || (input.InsuranceSalary > 0 && input.UnpaidDays >= 14);
        var insurance = HrmInsuranceCalculator.Calculate(rule, input.InsuranceSalary, input.Region, suspended);
        var employeeInsurance = insurance.Social + insurance.Health + insurance.Unemployment;
        var taxable = Math.Max(0, gross - exempt - exemptAllowance);
        var assessable = input.TaxMethod == "Progressive"
            ? Math.Max(0, taxable - employeeInsurance - rule.PersonalDeduction - input.Dependents * rule.DependentDeduction)
            : taxable;
        var tax = input.TaxMethod switch
        {
            "Flat10" => gross >= rule.FlatTaxThreshold ? Round(assessable * .10m) : 0,
            "NonResident" => Round(assessable * .20m),
            _ => Round(Progressive(assessable, brackets))
        };
        return new PayEstimateView(gross, insurance.Base, insurance.Social, insurance.Health, insurance.Unemployment,
            insurance.EmployerInsurance, insurance.Union, overtime, exempt, assessable, tax, gross - employeeInsurance - tax,
            gross + insurance.EmployerInsurance + insurance.Union, suspended);
    }

    public static decimal WeightedOvertimeHours(TimeOnly from, TimeOnly until, bool holiday, bool restDay, bool hadDaytimeOvertime,
        bool? nextHoliday = null, bool? nextRestDay = null)
    {
        var start = (decimal)from.ToTimeSpan().TotalMinutes;
        var end = (decimal)until.ToTimeSpan().TotalMinutes;
        if (end >= start) return WeightedMinutes(start, end, holiday, restDay, hadDaytimeOvertime) / 60m;
        // Keep the hours on the starting period, but price each calendar date separately.
        return (WeightedMinutes(start, 1440, holiday, restDay, hadDaytimeOvertime)
            + WeightedMinutes(0, end, nextHoliday ?? holiday, nextRestDay ?? restDay, false)) / 60m;
    }

    private static decimal WeightedMinutes(decimal start, decimal end, bool holiday, bool restDay, bool hadDaytimeOvertime)
    {
        var daytimeRate = holiday ? 3m : restDay ? 2m : 1.5m;
        var nightRate = holiday ? 3.9m : restDay ? 2.7m : hadDaytimeOvertime ? 2.1m : 2m;
        var dayMinutes = Math.Max(0, Math.Min(end, 22 * 60) - Math.Max(start, 6 * 60));
        return dayMinutes * daytimeRate + (end - start - dayMinutes) * nightRate;
    }

    private static decimal Progressive(decimal assessable, IReadOnlyList<TaxBracket> brackets)
    {
        decimal prior = 0;
        decimal tax = 0;
        foreach (var bracket in brackets)
        {
            var upper = bracket.Upper ?? assessable;
            tax += Math.Max(0, Math.Min(upper, assessable) - prior) * bracket.Rate;
            if (upper >= assessable) break;
            prior = upper;
        }
        return tax;
    }
}
