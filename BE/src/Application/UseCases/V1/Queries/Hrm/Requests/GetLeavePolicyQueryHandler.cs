namespace OnePortal.Application.UseCases.V1.Queries.Hrm.Requests;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed class GetLeavePolicyQueryHandler(IHrmStore store) : IQueryHandler<GetLeavePolicyQuery, LeavePolicyView>
{
    public Task<Result<LeavePolicyView>> Handle(GetLeavePolicyQuery request, CancellationToken cancellationToken) =>
        store.GetLeavePolicyAsync(cancellationToken);
}
