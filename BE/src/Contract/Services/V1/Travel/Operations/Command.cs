namespace OnePortal.Contract.Services.V1.Travel.Operations;

using OnePortal.Contract.Abstractions.Message;

using OnePortal.Contract.Services.V1.Travel.Catalog;

public sealed record SaveTravelTourCommand(Guid? Id, TourInput Input) : ICommand<object>;
public sealed record SaveTravelGuideCommand(Guid? Id, TravelGuideInput Input) : ICommand<object>;
public sealed record SaveTravelDepartureCommand(Guid? Id, TravelDepartureInput Input) : ICommand<object>;
public sealed record SaveTravelGuideBlockCommand(TravelGuideBlockInput Input) : ICommand<object>;
public sealed record RemoveTravelGuideBlockCommand(Guid Id) : ICommand<object>;
public sealed record ReviewTravelPaymentCommand(Guid Id, TravelPaymentReview Input) : ICommand<object>;

public sealed record CancelConfirmedBookingInput(string Reason, long Fee);
public sealed record CancelConfirmedBookingCommand(Guid Id, CancelConfirmedBookingInput Input) : ICommand<object>;
