namespace OnePortal.Contract.Services.V1.Hrm.Contracts;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListContractsQuery(int? ExpiringDays, Guid? EmployeeId, int? Page) : IQuery<IReadOnlyList<LaborContractView>>;
public sealed record ListAddendumsQuery(Guid Id) : IQuery<IReadOnlyList<AddendumView>>;
