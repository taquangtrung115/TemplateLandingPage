namespace OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed record TaxBracket(decimal? Upper, decimal Rate);
public sealed record InsuranceDeclarationView(Guid Id, Guid EmployeeId, string EmployeeCode, string EmployeeName, DateOnly EffectiveDate, string Action, decimal OldSalary, decimal NewSalary, string Reason, string Status, DateTime? SubmittedAtUtc, DateTime? ResolvedAtUtc, int Revision);
public sealed record InsuranceContributionView(Guid Id, string EmployeeCode, string EmployeeName, decimal InsuranceBase, decimal EmployeeSocial, decimal EmployeeHealth, decimal EmployeeUnemployment, decimal EmployerInsurance, decimal UnionFee, bool IsSuspended);
public sealed record StatutoryRuleView(Guid Id, string Name, DateOnly EffectiveFrom, decimal ReferenceWage, decimal MinWage1, decimal MinWage2, decimal MinWage3, decimal MinWage4, decimal PersonalDeduction, decimal DependentDeduction, decimal FlatTaxThreshold, decimal EmployeeSocialRate, decimal EmployeeHealthRate, decimal EmployeeUnemploymentRate, decimal EmployerSocialRate, decimal EmployerHealthRate, decimal EmployerUnemploymentRate, decimal UnionRate, IReadOnlyList<TaxBracket> Brackets, int Revision);
public sealed record InsuranceProfileView(Guid EmployeeId, string EmployeeName, string SocialInsuranceCode, string HealthCardNumber, string MedicalFacility, string Status, int Revision);
