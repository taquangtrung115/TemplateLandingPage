namespace OnePortal.Tests.Restaurant.Unit.Application.UseCases.V1.Queries.Reservations;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Restaurant.Reservations;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class RestaurantReservationsQueryHandlerTests
{
    [Fact]
    public Task GetAvailableTablesQueryPreservesStoreResult()
    {
        var request = new GetAvailableTablesQuery(Guid.NewGuid());
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, IReadOnlyList<TableView>>(
            token => target => target.GetAvailableTablesAsync(request.Id, token),
            (target, token) => new GetAvailableTablesQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task GetReservationsQueryPreservesStoreResult()
    {
        var request = new GetReservationsQuery(new DateOnly(2027, 1, 5), "Pending", 4, "Minh");
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, ReservationPage>(
            token => target => target.GetReservationsAsync(request.Date, request.Status, request.Page, request.Search, token),
            (target, token) => new GetReservationsQueryHandler(target).Handle(request, token),
            new ReservationPage([], true));
    }

    [Fact]
    public Task GetRestaurantFloorQueryPreservesStoreResult()
    {
        var request = new GetRestaurantFloorQuery();
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, FloorView>(
            token => target => target.GetFloorAsync(token),
            (target, token) => new GetRestaurantFloorQueryHandler(target).Handle(request, token),
            new FloorView(
                ObservedAtUtc: new DateTime(2027, 1, 5, 8, 0, 0, DateTimeKind.Utc),
                ClosesAtUtc: new DateTime(2027, 1, 6, 8, 0, 0, DateTimeKind.Utc),
                IsOpen: true,
                Tables: []));
    }

    [Fact]
    public Task TrackReservationQueryPreservesStoreResult()
    {
        var request = new TrackReservationQuery(new TrackReservationInput("TEST-001", "tracking key sample"));
        return HandlerResultAssertions.PreservesAsync<IRestaurantStore, GuestReservationView>(
            token => target => target.TrackReservationAsync(request.Input, token),
            (target, token) => new TrackReservationQueryHandler(target).Handle(request, token),
            new GuestReservationView(
                Code: "TEST-001",
                StartsAtUtc: new DateTime(2027, 1, 6, 8, 0, 0, DateTimeKind.Utc),
                EndsAtUtc: new DateTime(2027, 1, 7, 8, 0, 0, DateTimeKind.Utc),
                Guests: 5,
                Status: "Pending"));
    }
}
