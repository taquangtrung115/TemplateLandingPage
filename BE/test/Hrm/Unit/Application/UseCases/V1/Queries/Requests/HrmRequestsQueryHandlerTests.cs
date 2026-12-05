namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmRequestsQueryHandlerTests
{
    [Fact]
    public Task GetLeavePolicyQueryPreservesStoreResult()
    {
        var request = new GetLeavePolicyQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, LeavePolicyView>(
            token => target => target.GetLeavePolicyAsync(token),
            (target, token) => new GetLeavePolicyQueryHandler(target).Handle(request, token),
            new LeavePolicyView(2, 3, 3.25m, 4.25m, true, 7, 8, []));
    }

    [Fact]
    public Task ListBenefitPoliciesQueryPreservesStoreResult()
    {
        var request = new ListBenefitPoliciesQuery(true);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<BenefitPolicyView>>(
            token => target => target.ListBenefitPoliciesAsync(request.Self, token),
            (target, token) => new ListBenefitPoliciesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListLeaveBalancesQueryPreservesStoreResult()
    {
        var request = new ListLeaveBalancesQuery(2027, 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<LeaveBalanceView>>(
            token => target => target.ListLeaveBalancesAsync(request.Year, request.Page, token),
            (target, token) => new ListLeaveBalancesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListManagerRequestsQueryPreservesStoreResult()
    {
        var request = new ListManagerRequestsQuery(2, "Overdue");
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<RequestView>>(
            token => target => target.ListManagerRequestsAsync(request.Page, token, request.Deadline),
            (target, token) => new ListManagerRequestsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListRequestsQueryPreservesStoreResult()
    {
        var request = new ListRequestsQuery("Leave", "Pending", true, 5, "Overdue");
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<RequestView>>(
            token => target => target.ListRequestsAsync(request.Kind, request.Status, request.Self, request.Page, token, request.Deadline),
            (target, token) => new ListRequestsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListVehiclesQueryPreservesStoreResult()
    {
        var request = new ListVehiclesQuery(true);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<VehicleView>>(
            token => target => target.ListVehiclesAsync(request.Self, token),
            (target, token) => new ListVehiclesQueryHandler(target).Handle(request, token),
            []);
    }
}
