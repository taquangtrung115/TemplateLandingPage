namespace OnePortal.Contract.Services.V1.Travel.Bookings;

using OnePortal.Contract.Abstractions.Message;

public sealed record TrackBookingQuery(TravelAccess Input) : IQuery<object>;
