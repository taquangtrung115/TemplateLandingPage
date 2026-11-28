namespace OnePortal.Contract.Services.V1.Restaurant.Reservations;

public sealed record GuestReservationView(string Code, DateTime StartsAtUtc, DateTime EndsAtUtc, int Guests, string Status);
public sealed record ReservationView(Guid Id, string Code, string Name, string Phone, string Note, int Guests, DateTime StartsAtUtc, DateTime EndsAtUtc, string Status, Guid? DiningTableId, string? TableCode);
public sealed record ReservationPage(IReadOnlyList<ReservationView> Items, bool HasMore);
