namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Requests;
using OnePortal.Contract.Services.V1.Hrm.Requests;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmRequestsCommandHandlerTests
{
    [Fact]
    public Task CancelRequestCommandPreservesStoreResult()
    {
        var request = new CancelRequestCommand(
            Id: Guid.NewGuid(),
            Input: new ReviewRequestInput("decision sample", "note sample", 4, 4.25m, 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.CancelRequestAsync(request.Id, request.Input, token),
            (target, token) => new CancelRequestCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task ReassignApprovalCommandPreservesStoreResult()
    {
        var request = new ReassignApprovalCommand(
            Id: Guid.NewGuid(),
            Input: new ReassignApprovalInput(Guid.NewGuid(), "reason sample", 4));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.ReassignApprovalAsync(request.Id, request.Input, token),
            (target, token) => new ReassignApprovalCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task ReviewManagerRequestCommandPreservesStoreResult()
    {
        var request = new ReviewManagerRequestCommand(
            Id: Guid.NewGuid(),
            Input: new ReviewRequestInput("decision sample", "note sample", 4, 4.25m, 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.ReviewManagerRequestAsync(request.Id, request.Input, token),
            (target, token) => new ReviewManagerRequestCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task ReviewRequestCommandPreservesStoreResult()
    {
        var request = new ReviewRequestCommand(
            Id: Guid.NewGuid(),
            Input: new ReviewRequestInput("decision sample", "note sample", 4, 4.25m, 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.ReviewRequestAsync(request.Id, request.Input, token),
            (target, token) => new ReviewRequestCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task SaveBenefitPolicyCommandPreservesStoreResult()
    {
        var request = new SaveBenefitPolicyCommand(
            Id: Guid.NewGuid(),
            Input: new BenefitPolicyInput("TEST-001", "Sample record", 3.25m, "payout mode sample", true, true, 8));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveBenefitPolicyAsync(request.Id, request.Input, token),
            (target, token) => new SaveBenefitPolicyCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveLeaveBalanceCommandPreservesStoreResult()
    {
        var request = new SaveLeaveBalanceCommand(Guid.NewGuid(), new LeaveBalanceInput(2027, 2.25m, 4, 4.25m));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.SaveLeaveBalanceAsync(request.Id, request.Input, token),
            (target, token) => new SaveLeaveBalanceCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task SaveLeavePolicyCommandPreservesStoreResult()
    {
        var request = new SaveLeavePolicyCommand(new LeavePolicyInput(2, 3, 3.25m, 4.25m, true, 7, null));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.SaveLeavePolicyAsync(request.Input, token),
            (target, token) => new SaveLeavePolicyCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task SaveVehicleCommandPreservesStoreResult()
    {
        var request = new SaveVehicleCommand(Guid.NewGuid(), new VehicleInput("TEST-001", "Sample record", 4, true, 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveVehicleAsync(request.Id, request.Input, token),
            (target, token) => new SaveVehicleCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SubmitRequestCommandPreservesStoreResult()
    {
        var request = new SubmitRequestCommand(
            Input: new RequestInput(
                Kind: "Leave",
                Subject: "subject sample",
                Note: "note sample",
                StartDate: new DateOnly(2027, 1, 8),
                EndDate: new DateOnly(2027, 1, 9),
                StartTime: new TimeOnly(13, 30),
                EndTime: new TimeOnly(14, 30),
                VehicleId: Guid.NewGuid(),
                Quantity: 9.25m,
                BenefitPolicyId: Guid.NewGuid(),
                BenefitType: "benefit type sample",
                LeaveType: "leave type sample"),
            EmployeeId: Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SubmitRequestAsync(request.Input, request.EmployeeId, token),
            (target, token) => new SubmitRequestCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
