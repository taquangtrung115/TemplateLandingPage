namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed class ListJobsQueryHandler(IHrmStore store) : IQueryHandler<ListJobsQuery, IReadOnlyList<JobView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<JobView>>> Handle(ListJobsQuery request, CancellationToken cancellationToken) =>
        _store.ListJobsAsync(request.Slug, request.Public, request.Page, request.DemoPreview, cancellationToken);
}
