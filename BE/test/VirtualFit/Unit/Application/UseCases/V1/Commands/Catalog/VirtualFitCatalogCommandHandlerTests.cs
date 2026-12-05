namespace OnePortal.Tests.VirtualFit.Unit.Application.UseCases.V1.Commands.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.VirtualFit.Catalog;
using OnePortal.Contract.Services.V1.VirtualFit.Catalog;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class VirtualFitCatalogCommandHandlerTests
{
    [Fact]
    public Task DeleteProductImageCommandPreservesStoreResult()
    {
        var request = new DeleteProductImageCommand(Guid.NewGuid(), Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, bool>(
            token => target => target.DeleteProductImageAsync(request.ProductId, request.ImageId, token),
            (target, token) => new DeleteProductImageCommandHandler(target).Handle(request, token),
            true);
    }

    [Fact]
    public Task SaveCategoryCommandPreservesStoreResult()
    {
        var request = new SaveCategoryCommand(
            Id: Guid.NewGuid(),
            Input: new VfitCategoryInput(
                Slug: "sample-record",
                Name: "Sample record",
                Description: "description sample",
                ImageUrl: "image url sample",
                SortOrder: 6,
                IsActive: true,
                ExpectedRevision: 8));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitCategoryView>(
            token => target => target.SaveCategoryAsync(request.Id, request.Input, token),
            (target, token) => new SaveCategoryCommandHandler(target).Handle(request, token),
            new VfitCategoryView(
                Id: Guid.NewGuid(),
                Slug: "sample-record",
                Name: "Sample record",
                Description: "description sample",
                ImageUrl: "image url sample",
                SortOrder: 7,
                IsActive: true,
                Revision: 9));
    }

    [Fact]
    public Task SaveProductCommandPreservesStoreResult()
    {
        var request = new SaveProductCommand(
            Id: Guid.NewGuid(),
            Input: new VfitProductInput(
                CategoryId: Guid.NewGuid(),
                Code: "TEST-001",
                Slug: "sample-record",
                Name: "Sample record",
                Summary: "summary sample",
                Description: "description sample",
                BasePrice: 7.25m,
                CompareAtPrice: 8.25m,
                ThumbnailUrl: "thumbnail url sample",
                Gallery: null,
                TryOnEnabled: true,
                TryOnGarmentX: 12.25m,
                TryOnGarmentY: 13.25m,
                TryOnModelX: 14.25m,
                SortOrder: 16,
                IsFeatured: true,
                IsActive: true,
                ExpectedRevision: 19));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitProductView>(
            token => target => target.SaveProductAsync(request.Id, request.Input, token),
            (target, token) => new SaveProductCommandHandler(target).Handle(request, token),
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
    public Task SaveSkusCommandPreservesStoreResult()
    {
        var request = new SaveSkusCommand(
            Id: Guid.NewGuid(),
            Input: new VfitSkusInput(
                ExpectedRevision: 2,
                Skus: [new VfitSkuInput(
                    Id: Guid.NewGuid(),
                    SkuCode: "sku code sample",
                    Size: "size sample",
                    ColorName: "color name sample",
                    ColorHex: "color hex sample",
                    InitialStock: 7,
                    ReorderPoint: 8,
                    InitialCost: 8.25m,
                    IsActive: true)]));
        return HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitProductView>(
            token => target => target.SaveSkusAsync(request.Id, request.Input, token),
            (target, token) => new SaveSkusCommandHandler(target).Handle(request, token),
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
    public async Task UploadProductImageCommandPreservesStoreResult()
    {
        using var content = new MemoryStream([1, 2, 3]);
        var request = new UploadProductImageCommand(Guid.NewGuid(), content, 12_000L);
        await HandlerResultAssertions.PreservesAsync<IVirtualFitStore, VfitImageView>(
            token => target => target.UploadProductImageAsync(request.ProductId, request.Content, request.Length, token),
            (target, token) => new UploadProductImageCommandHandler(target).Handle(request, token),
            new VfitImageView("url sample"));
    }
}
