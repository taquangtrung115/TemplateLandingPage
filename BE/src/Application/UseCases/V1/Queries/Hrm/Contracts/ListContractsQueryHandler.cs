namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Contracts;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Contracts;

public sealed class ListContractsQueryHandler(IHrmStore store) : IQueryHandler<ListContractsQuery, IReadOnlyList<LaborContractView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<LaborContractView>>> Handle(ListContractsQuery request, CancellationToken cancellationToken) =>
        _store.ListContractsAsync(request.ExpiringDays, request.EmployeeId, request.Page, cancellationToken);
}
