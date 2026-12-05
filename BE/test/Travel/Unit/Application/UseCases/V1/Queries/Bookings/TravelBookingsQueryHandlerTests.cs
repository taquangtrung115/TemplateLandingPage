namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Queries.Bookings;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelBookingsQueryHandlerTests
{
    [Fact]
    public Task TrackBookingQueryPreservesStoreResult()
    {
        var request = new TrackBookingQuery(new TravelAccess("TEST-001", "sample-token"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.TrackAsync(request.Input, token),
            (target, token) => new TrackBookingQueryHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
