namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ListRequestsQueryHandler(IHrmStore store) : IQueryHandler<ListRequestsQuery, IReadOnlyList<RequestView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<RequestView>>> Handle(ListRequestsQuery request, CancellationToken cancellationToken) =>
        _store.ListRequestsAsync(request.Kind, request.Status, request.Self, request.Page, cancellationToken, request.Deadline);
}
