namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed class ListPayrollPeriodsQueryHandler(IHrmStore store) : IQueryHandler<ListPayrollPeriodsQuery, IReadOnlyList<PayrollPeriodView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<PayrollPeriodView>>> Handle(ListPayrollPeriodsQuery request, CancellationToken cancellationToken) =>
        _store.ListPayrollPeriodsAsync(cancellationToken);
}
