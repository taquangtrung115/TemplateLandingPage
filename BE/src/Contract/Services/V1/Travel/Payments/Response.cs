namespace OnePortal.Contract.Services.V1.Travel.Payments;

using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed record TravelPaymentInput(TravelAccess Access, string Provider);
public sealed record TravelPaymentRequest(long OrderNumber, long Amount, string BookingCode, DateTime ExpiresAtUtc);
public sealed record TravelPaymentLink(string CheckoutUrl, string? LinkId);
public sealed record TravelPaymentNotice(long OrderNumber, long Amount, string Reference, string? LinkId);
