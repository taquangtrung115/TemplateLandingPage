namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Commands.Payments;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Travel.Payments;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Payments;
using OnePortal.Testing.Unit;
using System.Text.Json;
using Xunit;

public sealed class TravelPaymentsCommandHandlerTests
{
    [Fact]
    public Task ReceiveTravelPaymentCommandPreservesStoreResult()
    {
        var request = new ReceiveTravelPaymentCommand(
            Provider: "payos",
            Payload: JsonSerializer.SerializeToElement(new { Reference = "TEST-001" }));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.ReceivePaymentAsync(request.Provider, request.Payload, token),
            (target, token) => new ReceiveTravelPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task StartTravelPaymentCommandPreservesStoreResult()
    {
        var request = new StartTravelPaymentCommand(
            Input: new TravelPaymentInput(new TravelAccess("TEST-001", "sample-token"), "payos"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.StartPaymentAsync(request.Input, token),
            (target, token) => new StartTravelPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
