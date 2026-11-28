namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class ListInsuranceContributionsQueryHandler(IHrmStore store) : IQueryHandler<ListInsuranceContributionsQuery, IReadOnlyList<InsuranceContributionView>>
{
    private readonly IHrmStore _store = store;
    public Task<Result<IReadOnlyList<InsuranceContributionView>>> Handle(ListInsuranceContributionsQuery request, CancellationToken cancellationToken) =>
        _store.ListInsuranceContributionsAsync(request.PeriodId, request.Page, cancellationToken);
}
