namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Queries.Stock;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Restaurant.Stock;
using OnePortal.Contract.Services.V1.Restaurant.Stock;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantStockQueryHandlerTests
{
    [Fact]
    public Task GetStockDocumentQueryPreservesStoreResult()
    {
        var request = new GetStockDocumentQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, StockDocumentView>(
            token => target => target.GetStockDocumentAsync(request.Id, token),
            (target, token) => new GetStockDocumentQueryHandler(target).Handle(request, token),
            new StockDocumentView(
                Document: new StockSummaryView(
                    Id: Guid.NewGuid(),
                    Kind: "Leave",
                    Reference: "reference sample",
                    Note: "note sample",
                    CreatedAtUtc: new DateTime(2027, 1, 9, 8, 0, 0, DateTimeKind.Utc),
                    Total: 12_000L,
                    TableCode: "table code sample",
                    ReversesId: Guid.NewGuid(),
                    IsReversed: true),
                StockLines: [],
                SaleLines: []));
    }

    [Fact]
    public Task GetStockDocumentsQueryPreservesStoreResult()
    {
        var request = new GetStockDocumentsQuery("Leave", 3, Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, StockPage>(
            token => target => target.GetStockDocumentsAsync(request.Kind, request.Page, request.IngredientId, token),
            (target, token) => new GetStockDocumentsQueryHandler(target).Handle(request, token),
            new StockPage([], true));
    }
}
