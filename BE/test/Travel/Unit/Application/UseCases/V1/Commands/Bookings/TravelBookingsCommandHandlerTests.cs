namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Commands.Bookings;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelBookingsCommandHandlerTests
{
    [Fact]
    public Task CancelBookingCommandPreservesStoreResult()
    {
        var request = new CancelBookingCommand(new TravelAccess("TEST-001", "sample-token"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.CancelAsync(request.Input, token),
            (target, token) => new CancelBookingCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task HoldBookingCommandPreservesStoreResult()
    {
        var request = new HoldBookingCommand(
            Input: new HoldBookingInput(
                DepartureId: Guid.NewGuid(),
                GuideId: Guid.NewGuid(),
                Guests: 4,
                QuotedAmount: 12_000L,
                Name: "Sample record",
                Email: "guest@example.test",
                Phone: "0912345678",
                Token: "sample-token",
                AcceptedPolicy: true));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.HoldAsync(request.Input, token),
            (target, token) => new HoldBookingCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
