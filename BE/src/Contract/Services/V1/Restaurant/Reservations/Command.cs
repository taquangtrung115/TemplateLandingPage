namespace OnePortal.Contract.Services.V1.Restaurant.Reservations;

using OnePortal.Contract.Abstractions.Message;

public sealed record CreateReservationInput(Guid RequestId, string? TrackingKey, string? Name, string? Phone, string? Note, DateOnly Date, int StartMinute, int Guests);
public sealed record ChangeReservationInput(string? Status, Guid? DiningTableId, string? ExpectedStatus, Guid? ExpectedDiningTableId);

public sealed record CreateReservationCommand(CreateReservationInput Input) : ICommand<GuestReservationView>;
public sealed record ChangeReservationCommand(Guid Id, ChangeReservationInput Input) : ICommand<ReservationView>;
