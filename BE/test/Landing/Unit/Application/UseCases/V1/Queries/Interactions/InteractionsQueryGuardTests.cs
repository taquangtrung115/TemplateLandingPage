namespace OnePortal.Tests.Landing.Unit.Application.UseCases.V1.Queries.Interactions;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Interactions.Helpers;
using OnePortal.Application.UseCases.V1.Queries.Interactions;
using OnePortal.Contract.Services.V1.Interactions;
using OnePortal.Domain.Repositories;
using Xunit;

public sealed class InteractionsQueryGuardTests
{
    [Fact]
    public async Task GetGuestbookByCustomizationIdQuery_WithoutVersion()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetGuestbookByCustomizationIdQuery(Guid.NewGuid(), Guid.NewGuid(), 4, 20, Guid.NewGuid(), true);
        var guestbookRepository = new Mock<IGuestbookRepository>(MockBehavior.Strict);
        var customizationRepository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var handler = new GetGuestbookByCustomizationIdQueryHandler(guestbookRepository.Object, customizationRepository.Object);

        var result = await handler.Handle(request with { VersionId = null }, cancellation.Token);

        Assert.Equal(InteractionErrors.VersionRequired, result.Error);
        guestbookRepository.VerifyNoOtherCalls();
        customizationRepository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetRsvpsByCustomizationIdQuery_WithoutVersion()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new GetRsvpsByCustomizationIdQuery(
            CustomizationId: Guid.NewGuid(),
            VersionId: Guid.NewGuid(),
            Page: 4,
            PageSize: 20,
            CurrentUserId: Guid.NewGuid(),
            IsAdmin: true,
            Search: "sample",
            Arrival: "arrival sample");
        var rsvpRepository = new Mock<IRsvpRepository>(MockBehavior.Strict);
        var customizationRepository = new Mock<ICustomizationRepository>(MockBehavior.Strict);
        var handler = new GetRsvpsByCustomizationIdQueryHandler(rsvpRepository.Object, customizationRepository.Object);

        var result = await handler.Handle(request with { VersionId = null }, cancellation.Token);

        Assert.Equal(InteractionErrors.VersionRequired, result.Error);
        rsvpRepository.VerifyNoOtherCalls();
        customizationRepository.VerifyNoOtherCalls();
    }
}
