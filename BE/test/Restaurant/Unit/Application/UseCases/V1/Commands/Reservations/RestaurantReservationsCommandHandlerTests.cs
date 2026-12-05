namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Commands.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Restaurant.Reservations;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantReservationsCommandHandlerTests
{
    [Fact]
    public Task ChangeReservationCommandPreservesStoreResult()
    {
        var request = new ChangeReservationCommand(
            Id: Guid.NewGuid(),
            Input: new ChangeReservationInput("Pending", Guid.NewGuid(), "expected status sample", Guid.NewGuid()));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, ReservationView>(
            token => target => target.ChangeReservationAsync(request.Id, request.Input, token),
            (target, token) => new ChangeReservationCommandHandler(target).Handle(request, token),
            new ReservationView(
                Id: Guid.NewGuid(),
                Code: "TEST-001",
                Name: "Sample record",
                Phone: "0912345678",
                Note: "note sample",
                Guests: 7,
                StartsAtUtc: new DateTime(2027, 1, 11, 8, 0, 0, DateTimeKind.Utc),
                EndsAtUtc: new DateTime(2027, 1, 12, 8, 0, 0, DateTimeKind.Utc),
                Status: "Pending",
                DiningTableId: Guid.NewGuid(),
                TableCode: "table code sample",
                IsWalkIn: true));
    }

    [Fact]
    public Task CreateReservationCommandPreservesStoreResult()
    {
        var request = new CreateReservationCommand(
            Input: new CreateReservationInput(
                RequestId: Guid.NewGuid(),
                TrackingKey: "tracking key sample",
                Name: "Sample record",
                Phone: "0912345678",
                Note: "note sample",
                Date: new DateOnly(2027, 1, 10),
                StartMinute: 8,
                Guests: 9));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, GuestReservationView>(
            token => target => target.CreateReservationAsync(request.Input, token),
            (target, token) => new CreateReservationCommandHandler(target).Handle(request, token),
            new GuestReservationView(
                Code: "TEST-001",
                StartsAtUtc: new DateTime(2027, 1, 6, 8, 0, 0, DateTimeKind.Utc),
                EndsAtUtc: new DateTime(2027, 1, 7, 8, 0, 0, DateTimeKind.Utc),
                Guests: 5,
                Status: "Pending"));
    }

    [Fact]
    public Task SeatWalkInCommandPreservesStoreResult()
    {
        var request = new SeatWalkInCommand(new SeatWalkInInput(Guid.NewGuid(), Guid.NewGuid(), "Sample record", 5, 6));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, ReservationView>(
            token => target => target.SeatWalkInAsync(request.Input, token),
            (target, token) => new SeatWalkInCommandHandler(target).Handle(request, token),
            new ReservationView(
                Id: Guid.NewGuid(),
                Code: "TEST-001",
                Name: "Sample record",
                Phone: "0912345678",
                Note: "note sample",
                Guests: 7,
                StartsAtUtc: new DateTime(2027, 1, 11, 8, 0, 0, DateTimeKind.Utc),
                EndsAtUtc: new DateTime(2027, 1, 12, 8, 0, 0, DateTimeKind.Utc),
                Status: "Pending",
                DiningTableId: Guid.NewGuid(),
                TableCode: "table code sample",
                IsWalkIn: true));
    }
}
