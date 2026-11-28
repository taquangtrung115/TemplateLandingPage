namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class ListInsuranceProfilesQueryHandler(IHrmStore store) : IQueryHandler<ListInsuranceProfilesQuery, IReadOnlyList<InsuranceProfileView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<InsuranceProfileView>>> Handle(ListInsuranceProfilesQuery request, CancellationToken cancellationToken) =>
        _store.ListInsuranceProfilesAsync(request.Self, request.Page, cancellationToken);
}
