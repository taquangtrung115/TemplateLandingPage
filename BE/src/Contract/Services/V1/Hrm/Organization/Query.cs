namespace OnePortal.Contract.Services.V1.Hrm.Organization;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetOrganizationQuery() : IQuery<OrganizationView>;
public sealed record ListEmployeesQuery(string? Search, int? Page, int? PageSize) : IQuery<IReadOnlyList<EmployeeView>>;
public sealed record GetEmployeeQuery(Guid Id) : IQuery<EmployeeView>;
public sealed record ListDependentsQuery(Guid Id) : IQuery<IReadOnlyList<DependentView>>;
