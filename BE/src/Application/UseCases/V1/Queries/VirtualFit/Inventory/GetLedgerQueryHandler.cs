namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetLedgerQueryHandler(IVirtualFitStore store) : IQueryHandler<GetLedgerQuery, VfitPage<VfitLedgerView>>
{
    public Task<Result<VfitPage<VfitLedgerView>>> Handle(GetLedgerQuery request, CancellationToken cancellationToken) =>
        store.GetLedgerAsync(request.Filter, cancellationToken);
}
