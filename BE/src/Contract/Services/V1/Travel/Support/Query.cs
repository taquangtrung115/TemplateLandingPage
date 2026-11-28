namespace OnePortal.Contract.Services.V1.Travel.Support;

using OnePortal.Contract.Abstractions.Message;
using OnePortal.Contract.Services.V1.Travel.Bookings;

public sealed record GetTravelSettingsQuery : IQuery<object>;
public sealed record TrackTravelTicketQuery(TravelAccess Input) : IQuery<object>;
