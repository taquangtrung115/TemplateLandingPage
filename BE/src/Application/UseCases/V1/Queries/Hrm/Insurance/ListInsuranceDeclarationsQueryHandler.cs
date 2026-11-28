namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Insurance;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Insurance;

public sealed class ListInsuranceDeclarationsQueryHandler(IHrmStore store) : IQueryHandler<ListInsuranceDeclarationsQuery, IReadOnlyList<InsuranceDeclarationView>>
{
    private readonly IHrmStore _store = store;

    public Task<Result<IReadOnlyList<InsuranceDeclarationView>>> Handle(ListInsuranceDeclarationsQuery request, CancellationToken cancellationToken) =>
        _store.ListInsuranceDeclarationsAsync(request.Year, request.Page, cancellationToken);
}
