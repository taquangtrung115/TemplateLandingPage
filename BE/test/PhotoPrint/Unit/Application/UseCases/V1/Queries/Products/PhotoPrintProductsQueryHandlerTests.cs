namespace OnePortal.Tests.PhotoPrint.Unit.Application.UseCases.V1.Queries.Products;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.PhotoPrint.Products;
using OnePortal.Contract.Services.V1.PhotoPrint.Products;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class PhotoPrintProductsQueryHandlerTests
{
    [Fact]
    public Task GetProductQueryPreservesStoreResult()
    {
        var request = new GetProductQuery("sample-record");
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.GetProductAsync(request.Slug, token),
            (target, token) => new GetProductQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SearchProductsQueryPreservesStoreResult()
    {
        var request = new SearchProductsQuery(
            Filter: new PhotoCatalogFilter(
                Search: "sample",
                CategorySlug: "category slug sample",
                Usage: "usage sample",
                Sort: "sort sample",
                Featured: true,
                Page: 7,
                PageSize: 20,
                IncludeInactive: true));
        return HandlerResultAssertions.PreservesAsync<IPhotoPrintStore, object>(
            token => target => target.SearchProductsAsync(request.Filter, token),
            (target, token) => new SearchProductsQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
