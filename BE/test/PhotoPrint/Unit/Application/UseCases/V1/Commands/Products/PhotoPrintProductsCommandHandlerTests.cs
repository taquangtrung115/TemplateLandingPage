namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Commands.Products;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.PhotoPrint.Products;
using OnePortal.Contract.Services.V1.PhotoPrint.Products;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintProductsCommandHandlerTests
{
    [Fact]
    public Task SaveCategoryCommandPreservesStoreResult()
    {
        var request = new SaveCategoryCommand(
            Id: Guid.NewGuid(),
            Input: new PhotoCategoryInput(
                Name: "Sample record",
                Slug: "sample-record",
                Description: "description sample",
                IconName: "icon name sample",
                ImageUrl: "image url sample",
                SortOrder: 7,
                IsActive: true));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SaveCategoryAsync(request.Id, request.Input, token),
            (target, token) => new SaveCategoryCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveProductCommandPreservesStoreResult()
    {
        var request = new SaveProductCommand(
            Id: Guid.NewGuid(),
            Input: new PhotoProductInput(
                CategoryId: Guid.NewGuid(),
                Code: "TEST-001",
                Name: "Sample record",
                Slug: "sample-record",
                ShortDescription: "short description sample",
                Description: "description sample",
                ThumbnailUrl: "thumbnail url sample",
                Gallery: null,
                PricingMode: "pricing mode sample",
                BasePrice: 10.25m,
                MinBillableAreaSqm: 11.25m,
                SupportsBatchUpload: true,
                ProductionTimeLabel: "production time label sample",
                ProductionHours: 15,
                RushSurchargePercent: 15.25m,
                PrintSizes: null,
                PaperOrSurfaceOptions: null,
                FinishingOptions: null,
                DiscountTiers: null,
                UsageTypes: null,
                DefaultModel3DType: "default model3dtype sample",
                IsFeatured: true,
                IsActive: true,
                MaxPhotosPerBatch: 25));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SaveProductAsync(request.Id, request.Input, token),
            (target, token) => new SaveProductCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
