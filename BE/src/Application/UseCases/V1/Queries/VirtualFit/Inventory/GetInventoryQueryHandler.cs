namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetInventoryQueryHandler(IVirtualFitStore store) : IQueryHandler<GetInventoryQuery, VfitPage<VfitInventorySkuView>>
{
    public Task<Result<VfitPage<VfitInventorySkuView>>> Handle(GetInventoryQuery request, CancellationToken cancellationToken) =>
        store.GetInventoryAsync(request.Filter, cancellationToken);
}
