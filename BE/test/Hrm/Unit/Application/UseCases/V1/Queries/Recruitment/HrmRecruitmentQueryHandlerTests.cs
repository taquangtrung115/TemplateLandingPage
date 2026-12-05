namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Recruitment;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmRecruitmentQueryHandlerTests
{
    [Fact]
    public Task ListCandidatesQueryPreservesStoreResult()
    {
        var request = new ListCandidatesQuery(Guid.NewGuid(), 3);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<CandidateView>>(
            token => target => target.ListCandidatesAsync(request.JobId, request.Page, token),
            (target, token) => new ListCandidatesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListJobsQueryPreservesStoreResult()
    {
        var request = new ListJobsQuery("sample-record", true, 4, false);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<JobView>>(
            token => target => target.ListJobsAsync(request.Slug, request.Public, request.Page, request.DemoPreview, token),
            (target, token) => new ListJobsQueryHandler(target).Handle(request, token),
            []);
    }
}
