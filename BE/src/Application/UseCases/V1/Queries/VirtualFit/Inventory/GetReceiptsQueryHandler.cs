namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Inventory;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Inventory;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetReceiptsQueryHandler(IVirtualFitStore store) : IQueryHandler<GetReceiptsQuery, VfitPage<VfitReceiptView>>
{
    public Task<Result<VfitPage<VfitReceiptView>>> Handle(GetReceiptsQuery request, CancellationToken cancellationToken) =>
        store.GetReceiptsAsync(request.Filter, cancellationToken);
}
