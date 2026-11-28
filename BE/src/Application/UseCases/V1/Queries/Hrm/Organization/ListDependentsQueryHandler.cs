namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class ListDependentsQueryHandler(IHrmStore store) : IQueryHandler<ListDependentsQuery, IReadOnlyList<DependentView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<DependentView>>> Handle(ListDependentsQuery request, CancellationToken cancellationToken) =>
        _store.ListDependentsAsync(request.Id, cancellationToken);
}
