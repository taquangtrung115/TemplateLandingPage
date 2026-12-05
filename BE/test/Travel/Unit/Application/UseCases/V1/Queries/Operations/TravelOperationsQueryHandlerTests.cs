namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Queries.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Travel.Operations;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelOperationsQueryHandlerTests
{
    [Fact]
    public Task GetDepartureReadinessQueryPreservesStoreResult()
    {
        var request = new GetDepartureReadinessQuery(2, 3);
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetDepartureReadinessAsync(request.Days, request.Page, token),
            (target, token) => new GetDepartureReadinessQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetGuideScheduleQueryPreservesStoreResult()
    {
        var request = new GetGuideScheduleQuery(
            GuideId: Guid.NewGuid(),
            From: new DateTimeOffset(2027, 1, 6, 8, 0, 0, TimeSpan.Zero),
            To: new DateTimeOffset(2027, 1, 7, 8, 0, 0, TimeSpan.Zero));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetScheduleAsync(request.GuideId, request.From, request.To, token),
            (target, token) => new GetGuideScheduleQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetTravelManifestQueryPreservesStoreResult()
    {
        var request = new GetTravelManifestQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetManifestAsync(request.DepartureId, token),
            (target, token) => new GetTravelManifestQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task GetTravelOperationsQueryPreservesStoreResult()
    {
        var request = new GetTravelOperationsQuery("bookings", 3, true);
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetOperationsAsync(request.Section, request.Page, request.IncludePageInfo, token),
            (target, token) => new GetTravelOperationsQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
