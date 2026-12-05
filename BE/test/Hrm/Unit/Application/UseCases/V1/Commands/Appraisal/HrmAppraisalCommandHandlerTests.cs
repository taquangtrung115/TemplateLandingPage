namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Appraisal;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmAppraisalCommandHandlerTests
{
    [Fact]
    public Task SaveCycleCommandPreservesStoreResult()
    {
        var request = new SaveCycleCommand(
            Id: Guid.NewGuid(),
            Input: new CycleInput(
                Name: "Sample record",
                StartDate: new DateOnly(2027, 1, 6),
                EndDate: new DateOnly(2027, 1, 7),
                DueDate: new DateOnly(2027, 1, 8),
                Status: "Pending",
                ExpectedRevision: 7,
                Criteria: null));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveCycleAsync(request.Id, request.Input, token),
            (target, token) => new SaveCycleCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SavePerformanceReviewCommandPreservesStoreResult()
    {
        var request = new SavePerformanceReviewCommand(
            Id: Guid.NewGuid(),
            Input: new PerformanceInput(Guid.NewGuid(), Guid.NewGuid(), 3.25m, "feedback sample", true, 7, null),
            Self: true);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SavePerformanceReviewAsync(request.Id, request.Input, request.Self, token),
            (target, token) => new SavePerformanceReviewCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SubmitSelfReviewCommandPreservesStoreResult()
    {
        var request = new SubmitSelfReviewCommand(
            Id: Guid.NewGuid(),
            Input: new PerformanceInput(Guid.NewGuid(), Guid.NewGuid(), 3.25m, "feedback sample", true, 7, null));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SubmitSelfReviewAsync(request.Id, request.Input, token),
            (target, token) => new SubmitSelfReviewCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
