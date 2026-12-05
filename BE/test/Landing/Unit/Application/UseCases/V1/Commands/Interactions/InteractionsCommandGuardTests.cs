namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Commands.Interactions;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Interactions;
using OnePortal.Contract.Services.V1.Interactions;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class InteractionsCommandGuardTests
{
    [Fact]
    public async Task SetRsvpArrivalCommand_MissingRecord()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new SetRsvpArrivalCommand(
            CustomizationId: Guid.NewGuid(),
            VersionId: Guid.NewGuid(),
            EntryId: Guid.NewGuid(),
            Input: new RsvpArrivalInput(true, new DateTimeOffset(2027, 1, 6, 8, 0, 0, TimeSpan.Zero)),
            CurrentUserId: Guid.NewGuid(),
            IsAdmin: true);
        var entries = new Mock<IRsvpRepository>(MockBehavior.Strict);
        var customizations = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        customizations.Setup(target => target.ReadAccessAsync(request.CustomizationId, cancellation.Token)).ReturnsAsync(() => null);
        var handler = new SetRsvpArrivalCommandHandler(entries.Object, customizations.Object);

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(InteractionErrors.NotFound, result.Error);
        customizations.Verify(target => target.ReadAccessAsync(request.CustomizationId, cancellation.Token), Times.Once);
        entries.VerifyNoOtherCalls();
        customizations.VerifyNoOtherCalls();
    }
}
