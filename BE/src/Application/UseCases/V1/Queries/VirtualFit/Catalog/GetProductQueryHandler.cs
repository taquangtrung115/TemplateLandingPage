namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class GetProductQueryHandler(IVirtualFitStore store) : IQueryHandler<GetProductQuery, VfitProductView>
{
    public Task<Result<VfitProductView>> Handle(GetProductQuery request, CancellationToken cancellationToken) =>
        store.GetProductAsync(request.Slug, cancellationToken);
}
