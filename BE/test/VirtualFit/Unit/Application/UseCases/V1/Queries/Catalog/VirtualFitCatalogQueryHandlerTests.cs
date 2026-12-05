namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Queries.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.VirtualFit.Catalog;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitCatalogQueryHandlerTests
{
    [Fact]
    public Task GetProductImageQueryPreservesStoreResult()
    {
        var request = new GetProductImageQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitImageFile>(
            token => target => target.GetProductImageAsync(request.Id, token),
            (target, token) => new GetProductImageQueryHandler(target).Handle(request, token),
            new VfitImageFile([1, 2, 3], "content type sample"));
    }

    [Fact]
    public Task GetProductQueryPreservesStoreResult()
    {
        var request = new GetProductQuery("sample-record");
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitProductView>(
            token => target => target.GetProductAsync(request.Slug, token),
            (target, token) => new GetProductQueryHandler(target).Handle(request, token),
            new VfitProductView(
                Id: Guid.NewGuid(),
                CategoryId: Guid.NewGuid(),
                Code: "TEST-001",
                Slug: "sample-record",
                Name: "Sample record",
                Summary: "summary sample",
                Description: "description sample",
                BasePrice: 8.25m,
                CompareAtPrice: 9.25m,
                ThumbnailUrl: "thumbnail url sample",
                Gallery: [],
                Colors: [],
                Sizes: [],
                TryOnEnabled: true,
                TryOnGarmentX: 15.25m,
                TryOnGarmentY: 16.25m,
                TryOnModelX: 17.25m,
                SortOrder: 19,
                IsFeatured: true,
                IsActive: true,
                Revision: 22,
                VariantSkus: []));
    }

    [Fact]
    public Task ListProductImagesQueryPreservesStoreResult()
    {
        var request = new ListProductImagesQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, IReadOnlyList<VfitProductImageView>>(
            token => target => target.ListProductImagesAsync(request.ProductId, token),
            (target, token) => new ListProductImagesQueryHandler(target).Handle(request, token),
            []);
    }
}
