namespace OnePortal.Application.Services.Hrm;

using OnePortal.Domain.Entities.Hrm;

public static class HrmInsuranceCalculator
{
    public static (decimal Base, decimal Social, decimal Health, decimal Unemployment, decimal EmployerInsurance, decimal Union) Calculate(
        HrmStatutoryRule rule, decimal salary, int region, bool suspended)
    {
        if (salary <= 0 || suspended) return default;
        var minimum = region switch { 1 => rule.MinWage1, 2 => rule.MinWage2, 3 => rule.MinWage3, _ => rule.MinWage4 };
        var protectedSalary = Math.Max(minimum, salary);
        var basis = Math.Min(protectedSalary, 20 * rule.ReferenceWage);
        var unemploymentBase = Math.Min(protectedSalary, 20 * minimum);
        return (basis, Round(basis * rule.EmployeeSocialRate), Round(basis * rule.EmployeeHealthRate),
            Round(unemploymentBase * rule.EmployeeUnemploymentRate),
            Round(basis * rule.EmployerSocialRate) + Round(basis * rule.EmployerHealthRate) + Round(unemploymentBase * rule.EmployerUnemploymentRate),
            Round(basis * rule.UnionRate));
    }

    public static decimal Sickness(decimal previousMonthBasis, decimal claimDays) => Round(previousMonthBasis / 24 * .75m * claimDays);
    public static decimal Maternity(decimal sixMonthAverageBasis, int children) => Round(sixMonthAverageBasis * (5 + children));
    public static decimal ChildbirthLumpSum(decimal referenceWage, int children) => Round(2 * referenceWage * children);
    public static decimal Recovery(decimal referenceWage, decimal approvedDays) => Round(.30m * referenceWage * approvedDays);

    internal static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);
}
