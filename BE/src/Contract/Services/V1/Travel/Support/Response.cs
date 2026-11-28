namespace OnePortal.Contract.Services.V1.Travel.Support;

using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed record TravelSettingsInput(string Brand, string? ZaloUrl, string? FacebookUrl, string? MessengerUrl,
    string? Phone, string? Email, string? Hours, int GuideBufferMinutes);
public sealed record TravelTicketInput(string Name, string Email, string Message, string Token, TravelAccess? Booking);
public sealed record TravelTicketReply(string Status, string? Reply);
