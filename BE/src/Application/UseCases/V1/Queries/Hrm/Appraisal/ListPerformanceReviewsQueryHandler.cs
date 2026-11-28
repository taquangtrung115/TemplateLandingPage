namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Appraisal;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Appraisal;

public sealed class ListPerformanceReviewsQueryHandler(IHrmStore store) : IQueryHandler<ListPerformanceReviewsQuery, IReadOnlyList<ReviewView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<ReviewView>>> Handle(ListPerformanceReviewsQuery request, CancellationToken cancellationToken) =>
        _store.ListPerformanceReviewsAsync(request.CycleId, request.Self, cancellationToken);
}
