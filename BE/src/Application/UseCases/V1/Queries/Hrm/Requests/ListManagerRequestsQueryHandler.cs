namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ListManagerRequestsQueryHandler(IHrmStore store) : IQueryHandler<ListManagerRequestsQuery, IReadOnlyList<RequestView>>
{
    public Task<Result<IReadOnlyList<RequestView>>> Handle(ListManagerRequestsQuery request, CancellationToken cancellationToken) =>
        store.ListManagerRequestsAsync(request.Page, cancellationToken, request.Deadline);
}
