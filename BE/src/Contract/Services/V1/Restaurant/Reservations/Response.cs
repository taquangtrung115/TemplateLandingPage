namespace OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed record GuestReservationView(string Code, DateTime StartsAtUtc, DateTime EndsAtUtc, int Guests, string Status);
public sealed record ReservationView(Guid Id, string Code, string Name, string Phone, string Note, int Guests, DateTime StartsAtUtc, DateTime EndsAtUtc, string Status, Guid? DiningTableId, string? TableCode, bool IsWalkIn = false);
public sealed record ReservationPage(IReadOnlyList<ReservationView> Items, bool HasMore);
public sealed record FloorVisit(Guid Id, string Name, int Guests, DateTime StartsAtUtc, DateTime EndsAtUtc, bool IsWalkIn);
public sealed record FloorTable(Guid Id, string Code, string Area, int Seats, FloorVisit? Seated, FloorVisit? NextReservation);
public sealed record FloorView(DateTime ObservedAtUtc, DateTime ClosesAtUtc, bool IsOpen, IReadOnlyList<FloorTable> Tables);
