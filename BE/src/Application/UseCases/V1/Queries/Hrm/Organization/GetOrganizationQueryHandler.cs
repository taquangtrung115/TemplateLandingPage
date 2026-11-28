namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class GetOrganizationQueryHandler(IHrmStore store) : IQueryHandler<GetOrganizationQuery, OrganizationView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<OrganizationView>> Handle(GetOrganizationQuery request, CancellationToken cancellationToken) =>
        _store.GetOrganizationAsync(cancellationToken);
}
