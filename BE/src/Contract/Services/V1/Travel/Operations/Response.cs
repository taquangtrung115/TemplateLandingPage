namespace OnePortal.Contract.Services.V1.Travel.Operations;

public sealed record TravelGuideInput(string Name, string Bio, string Languages, Guid[] TourIds, bool IsActive);
public sealed record TravelDepartureInput(Guid TourId, Guid? GuideId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsOpen);
public sealed record TravelGuideBlockInput(Guid GuideId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Reason);
public sealed record TravelPaymentReview(string Note, bool IsRefunded);
