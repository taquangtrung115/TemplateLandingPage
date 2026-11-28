namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed class GetEmployeeQueryHandler(IHrmStore store) : IQueryHandler<GetEmployeeQuery, EmployeeView>
{
    private readonly IHrmStore _store = store;

    public Task<Result<EmployeeView>> Handle(GetEmployeeQuery request, CancellationToken cancellationToken) =>
        _store.GetEmployeeAsync(request.Id, cancellationToken);
}
