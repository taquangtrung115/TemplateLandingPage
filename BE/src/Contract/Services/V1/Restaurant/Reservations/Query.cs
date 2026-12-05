namespace OnePortal.Contract.Services.V1.Restaurant.Reservations;

using OnePortal.Contract.Abstractions.Message;

public sealed record GetRestaurantFloorQuery : IQuery<FloorView>;

public sealed record TrackReservationInput(string? Code, string? TrackingKey);

public sealed record TrackReservationQuery(TrackReservationInput Input) : IQuery<GuestReservationView>;
public sealed record GetReservationsQuery(DateOnly? Date, string? Status, int Page, string? Search = null) : IQuery<ReservationPage>;

public sealed record GetAvailableTablesQuery(Guid Id) : IQuery<IReadOnlyList<OnePortal.Contract.Services.V1.Restaurant.Catalog.TableView>>;
