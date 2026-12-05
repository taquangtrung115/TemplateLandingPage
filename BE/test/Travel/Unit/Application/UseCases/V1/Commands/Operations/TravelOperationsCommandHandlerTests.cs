namespace OnePortal.Tests.Travel.Unit.Application.UseCases.V1.Commands.Operations;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Travel.Operations;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class TravelOperationsCommandHandlerTests
{
    [Fact]
    public Task RemoveTravelGuideBlockCommandPreservesStoreResult()
    {
        var request = new RemoveTravelGuideBlockCommand(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.RemoveBlockAsync(request.Id, token),
            (target, token) => new RemoveTravelGuideBlockCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task ReviewTravelPaymentCommandPreservesStoreResult()
    {
        var request = new ReviewTravelPaymentCommand(Guid.NewGuid(), new TravelPaymentReview("note sample", true));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.ReviewPaymentAsync(request.Id, request.Input, token),
            (target, token) => new ReviewTravelPaymentCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveTravelDepartureCommandPreservesStoreResult()
    {
        var request = new SaveTravelDepartureCommand(
            Id: Guid.NewGuid(),
            Input: new TravelDepartureInput(
                TourId: Guid.NewGuid(),
                GuideId: Guid.NewGuid(),
                StartsAt: new DateTimeOffset(2027, 1, 7, 8, 0, 0, TimeSpan.Zero),
                EndsAt: new DateTimeOffset(2027, 1, 8, 8, 0, 0, TimeSpan.Zero),
                Capacity: 6,
                IsOpen: true));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SaveDepartureAsync(request.Id, request.Input, token),
            (target, token) => new SaveTravelDepartureCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveTravelGuideBlockCommandPreservesStoreResult()
    {
        var request = new SaveTravelGuideBlockCommand(
            Input: new TravelGuideBlockInput(
                GuideId: Guid.NewGuid(),
                StartsAt: new DateTimeOffset(2027, 1, 6, 8, 0, 0, TimeSpan.Zero),
                EndsAt: new DateTimeOffset(2027, 1, 7, 8, 0, 0, TimeSpan.Zero),
                Reason: "reason sample"));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SaveBlockAsync(request.Input, token),
            (target, token) => new SaveTravelGuideBlockCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveTravelGuideCommandPreservesStoreResult()
    {
        var request = new SaveTravelGuideCommand(
            Id: Guid.NewGuid(),
            Input: new TravelGuideInput("Sample record", "bio sample", "languages sample", [Guid.NewGuid()], true));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SaveGuideAsync(request.Id, request.Input, token),
            (target, token) => new SaveTravelGuideCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }

    [Fact]
    public Task SaveTravelTourCommandPreservesStoreResult()
    {
        var request = new SaveTravelTourCommand(
            Id: Guid.NewGuid(),
            Input: new TourInput(
                Slug: "sample-record",
                Title: "Sample title",
                Destination: "destination sample",
                Country: "country sample",
                TimeZone: "time zone sample",
                Summary: "summary sample",
                ImageUrl: "image url sample",
                MeetingPoint: "meeting point sample",
                Included: "included sample",
                Policy: "policy sample",
                Mode: "month",
                Days: 13,
                Price: 12_000L,
                IsPublished: true,
                Itinerary: [new TravelStop(2, "time sample", "Sample title", "description sample")]));
        return HandlerResultAssertions.PreservesAsync<ITravelStore, object>(
            token => target => target.SaveTourAsync(request.Id, request.Input, token),
            (target, token) => new SaveTravelTourCommandHandler(target).Handle(request, token),
            new { Id = Guid.NewGuid() });
    }
}
