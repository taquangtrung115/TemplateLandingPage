namespace OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;

public sealed class ListProductImagesQueryHandler(IVirtualFitStore store) : IQueryHandler<ListProductImagesQuery, IReadOnlyList<VfitProductImageView>>
{
    public Task<Result<IReadOnlyList<VfitProductImageView>>> Handle(ListProductImagesQuery request, CancellationToken cancellationToken) =>
        store.ListProductImagesAsync(request.ProductId, cancellationToken);
}
