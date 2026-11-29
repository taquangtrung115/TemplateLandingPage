namespace OnePortal.Contract.Services.V1.Hrm.Requests;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListRequestsQuery(string? Kind, string? Status, bool Self, int? Page, string? Deadline = null) : IQuery<IReadOnlyList<RequestView>>;
public sealed record ListVehiclesQuery(bool Self) : IQuery<IReadOnlyList<VehicleView>>;
public sealed record ListBenefitPoliciesQuery(bool Self) : IQuery<IReadOnlyList<BenefitPolicyView>>;
public sealed record ListLeaveBalancesQuery(int? Year, int? Page) : IQuery<IReadOnlyList<LeaveBalanceView>>;
public sealed record GetLeavePolicyQuery : IQuery<LeavePolicyView>;
public sealed record ListManagerRequestsQuery(int? Page, string? Deadline = null) : IQuery<IReadOnlyList<RequestView>>;
