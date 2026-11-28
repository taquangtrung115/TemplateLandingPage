namespace OnePortal.Contract.Services.V1.Hrm.Contracts;

public sealed record LaborContractView(Guid Id, Guid EmployeeId, string EmployeeName, string ContractNumber, string ContractType, DateOnly SignedDate, DateOnly EffectiveFrom, DateOnly? EffectiveTo, decimal BaseSalary, decimal InsuranceSalary, string TaxMethod, string Status, string Note, int Revision);
public sealed record AddendumView(Guid Id, string AddendumNumber, DateOnly EffectiveFrom, decimal BaseSalary, decimal InsuranceSalary, string Summary, int Revision);
