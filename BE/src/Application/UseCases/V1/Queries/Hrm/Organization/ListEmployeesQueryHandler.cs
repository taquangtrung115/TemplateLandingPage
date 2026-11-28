namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class ListEmployeesQueryHandler(IHrmStore store) : IQueryHandler<ListEmployeesQuery, IReadOnlyList<EmployeeView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<EmployeeView>>> Handle(ListEmployeesQuery request, CancellationToken cancellationToken) =>
        _store.ListEmployeesAsync(request.Search, request.Page, request.PageSize, cancellationToken);
}
