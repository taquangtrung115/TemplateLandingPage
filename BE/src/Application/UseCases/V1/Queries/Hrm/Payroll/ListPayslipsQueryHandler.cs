namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed class ListPayslipsQueryHandler(IHrmStore store) : IQueryHandler<ListPayslipsQuery, IReadOnlyList<PayslipView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<PayslipView>>> Handle(ListPayslipsQuery request, CancellationToken cancellationToken) =>
        _store.ListPayslipsAsync(request.PeriodId, request.Id, request.Self, request.Page, cancellationToken);
}
