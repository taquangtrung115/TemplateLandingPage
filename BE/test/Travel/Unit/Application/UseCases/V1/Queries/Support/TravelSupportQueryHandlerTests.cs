namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Queries.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Travel.Support;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Support;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelSupportQueryHandlerTests
{
    [Fact]
    public Task GetTravelSettingsQueryPreservesStoreResult()
    {
        var request = new GetTravelSettingsQuery();
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.GetSettingsAsync(token),
            (target, token) => new GetTravelSettingsQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task TrackTravelTicketQueryPreservesStoreResult()
    {
        var request = new TrackTravelTicketQuery(new TravelAccess("TEST-001", "sample-token"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.TrackTicketAsync(request.Input, token),
            (target, token) => new TrackTravelTicketQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
