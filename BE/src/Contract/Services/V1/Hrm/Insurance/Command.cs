namespace OnePortal.Contract.Services.V1.Hrm.Insurance;

using OnePortal.Contract.Abstractions.Message;

public sealed record InsuranceDeclarationInput(Guid EmployeeId, DateOnly EffectiveDate, string? Action, decimal OldSalary, decimal NewSalary, string? Reason, int ExpectedRevision);
public sealed record DeclarationStatusInput(string? Status, int ExpectedRevision);
public sealed record SuggestDeclarationsInput(Guid AttendancePeriodId);

public sealed record SaveDeclarationCommand(Guid Id, InsuranceDeclarationInput Input) : ICommand<Guid>;
public sealed record UpdateDeclarationStatusCommand(Guid Id, DeclarationStatusInput Input) : ICommand<bool>;
public sealed record SuggestInsuranceDeclarationsCommand(Guid AttendancePeriodId) : ICommand<int>;

public sealed record StatutoryRuleInput(string? Name, DateOnly EffectiveFrom, decimal ReferenceWage, decimal MinWage1, decimal MinWage2, decimal MinWage3, decimal MinWage4, decimal PersonalDeduction, decimal DependentDeduction, decimal FlatTaxThreshold, decimal EmployeeSocialRate, decimal EmployeeHealthRate, decimal EmployeeUnemploymentRate, decimal EmployerSocialRate, decimal EmployerHealthRate, decimal EmployerUnemploymentRate, decimal UnionRate, IReadOnlyList<TaxBracket>? Brackets, int ExpectedRevision);
public sealed record InsuranceProfileInput(string? SocialInsuranceCode, string? HealthCardNumber, string? MedicalFacility, string? Status, int ExpectedRevision);

public sealed record SaveRuleCommand(Guid Id, StatutoryRuleInput Input) : ICommand<Guid>;
public sealed record SaveInsuranceProfileCommand(Guid Id, InsuranceProfileInput Input) : ICommand<bool>;
