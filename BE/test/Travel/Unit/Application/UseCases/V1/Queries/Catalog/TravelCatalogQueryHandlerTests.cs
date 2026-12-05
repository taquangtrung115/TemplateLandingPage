namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Queries.Catalog;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelCatalogQueryHandlerTests
{
    [Fact]
    public Task GetAvailabilityQueryPreservesStoreResult()
    {
        var request = new GetAvailabilityQuery(Guid.NewGuid(), 3);
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetAvailabilityAsync(request.DepartureId, request.Guests, token),
            (target, token) => new GetAvailabilityQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetTourQueryPreservesStoreResult()
    {
        var request = new GetTourQuery("sample-record");
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetTourAsync(request.Slug, token),
            (target, token) => new GetTourQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SearchToursQueryPreservesStoreResult()
    {
        var request = new SearchToursQuery(
            Search: "sample",
            Region: "region sample",
            Mode: "month",
            From: new DateOnly(2027, 1, 8),
            To: new DateOnly(2027, 1, 9),
            Guests: 7,
            Page: 8,
            Size: 9);
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SearchAsync(request, token),
            (target, token) => new SearchToursQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
