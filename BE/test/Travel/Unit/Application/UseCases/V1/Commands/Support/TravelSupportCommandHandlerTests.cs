namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Commands.Support;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Travel.Support;
using OnePortal.Contract.Services.V1.Travel.Support;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelSupportCommandHandlerTests
{
    [Fact]
    public Task CreateTravelTicketCommandPreservesStoreResult()
    {
        var request = new CreateTravelTicketCommand(
            Input: new TravelTicketInput("Sample record", "guest@example.test", "message sample", "sample-token", null));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.CreateTicketAsync(request.Input, token),
            (target, token) => new CreateTravelTicketCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task ReplyTravelTicketCommandPreservesStoreResult()
    {
        var request = new ReplyTravelTicketCommand(Guid.NewGuid(), new TravelTicketReply("Pending", "reply sample"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.ReplyTicketAsync(request.Id, request.Input, token),
            (target, token) => new ReplyTravelTicketCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveTravelSettingsCommandPreservesStoreResult()
    {
        var request = new SaveTravelSettingsCommand(
            Input: new TravelSettingsInput(
                Brand: "brand sample",
                ZaloUrl: "zalo url sample",
                FacebookUrl: "facebook url sample",
                MessengerUrl: "messenger url sample",
                Phone: "0912345678",
                Email: "guest@example.test",
                Hours: "hours sample",
                GuideBufferMinutes: 9));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SaveSettingsAsync(request.Input, token),
            (target, token) => new SaveTravelSettingsCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
