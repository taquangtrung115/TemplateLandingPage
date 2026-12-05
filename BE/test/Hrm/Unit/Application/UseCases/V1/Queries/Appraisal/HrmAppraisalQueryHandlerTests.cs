namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Appraisal;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmAppraisalQueryHandlerTests
{
    [Fact]
    public Task ListCyclesQueryPreservesStoreResult()
    {
        var request = new ListCyclesQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<CycleView>>(
            token => target => target.ListCyclesAsync(token),
            (target, token) => new ListCyclesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListPerformanceReviewsQueryPreservesStoreResult()
    {
        var request = new ListPerformanceReviewsQuery(Guid.NewGuid(), true);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<ReviewView>>(
            token => target => target.ListPerformanceReviewsAsync(request.CycleId, request.Self, token),
            (target, token) => new ListPerformanceReviewsQueryHandler(target).Handle(request, token),
            []);
    }
}
