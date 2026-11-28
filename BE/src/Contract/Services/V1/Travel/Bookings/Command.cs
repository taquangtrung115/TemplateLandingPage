namespace OnePortal.Contract.Services.V1.Travel.Bookings;

using OnePortal.Contract.Abstractions.Message;

public sealed record HoldBookingCommand(HoldBookingInput Input) : ICommand<object>;
public sealed record CancelBookingCommand(TravelAccess Input) : ICommand<object>;
