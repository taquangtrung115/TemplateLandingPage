namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed class EstimatePayQueryHandler(IHrmStore store) : IQueryHandler<EstimatePayQuery, PayEstimateView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<PayEstimateView>> Handle(EstimatePayQuery request, CancellationToken cancellationToken) =>
        _store.EstimatePayAsync(request.Input, cancellationToken);
}
