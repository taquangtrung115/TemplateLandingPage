namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Contract.Services.V1.VirtualFit;

public sealed class GetProductsQueryHandler(IVirtualFitStore store) : IQueryHandler<GetProductsQuery, VfitPage<VfitProductView>>
{
    public Task<Result<VfitPage<VfitProductView>>> Handle(GetProductsQuery request, CancellationToken cancellationToken) =>
        store.GetProductsAsync(request.Filter, cancellationToken);
}
