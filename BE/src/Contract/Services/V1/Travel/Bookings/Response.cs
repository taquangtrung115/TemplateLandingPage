namespace OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed record TravelAccess(string Code, string Token);
public sealed record HoldBookingInput(Guid DepartureId, Guid? GuideId, int Guests, long QuotedAmount, string Name, string Email,
    string Phone, string Token, bool AcceptedPolicy);
