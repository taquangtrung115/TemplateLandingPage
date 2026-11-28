namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class ListLeaveBalancesQueryHandler(IHrmStore store) : IQueryHandler<ListLeaveBalancesQuery, IReadOnlyList<LeaveBalanceView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<LeaveBalanceView>>> Handle(ListLeaveBalancesQuery request, CancellationToken cancellationToken) =>
        _store.ListLeaveBalancesAsync(request.Year, request.Page, cancellationToken);
}
