namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Contracts;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Contracts;

public sealed class ListAddendumsQueryHandler(IHrmStore store) : IQueryHandler<ListAddendumsQuery, IReadOnlyList<AddendumView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<AddendumView>>> Handle(ListAddendumsQuery request, CancellationToken cancellationToken) =>
        _store.ListAddendumsAsync(request.Id, cancellationToken);
}
