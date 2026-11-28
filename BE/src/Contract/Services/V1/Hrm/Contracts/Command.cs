namespace OnePortal.Contract.Services.V1.Hrm.Contracts;

using OnePortal.Contract.Abstractions.Message;

public sealed record ContractInput(Guid EmployeeId, string? ContractNumber, string? ContractType, DateOnly SignedDate, DateOnly EffectiveFrom, DateOnly? EffectiveTo, decimal BaseSalary, decimal InsuranceSalary, string? TaxMethod, string? Status, string? Note, int ExpectedRevision);
public sealed record AddendumInput(string? AddendumNumber, DateOnly EffectiveFrom, decimal BaseSalary, decimal InsuranceSalary, string? Summary);

public sealed record SaveContractCommand(Guid Id, ContractInput Input) : ICommand<Guid>;
public sealed record CreateAddendumCommand(Guid Id, AddendumInput Input) : ICommand<Guid>;
