namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Recruitment;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Recruitment;

public sealed class ListCandidatesQueryHandler(IHrmStore store) : IQueryHandler<ListCandidatesQuery, IReadOnlyList<CandidateView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<CandidateView>>> Handle(ListCandidatesQuery request, CancellationToken cancellationToken) =>
        _store.ListCandidatesAsync(request.JobId, request.Page, cancellationToken);
}
