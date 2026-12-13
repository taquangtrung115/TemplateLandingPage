namespace OnePortal.Contract.Services.V1.Travel.Operations;

public sealed record TravelGuideInput(string Name, string Bio, string Languages, Guid[] TourIds, bool IsActive);
public sealed record TravelDepartureInput(Guid TourId, Guid? GuideId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, int Capacity, bool IsOpen);
public sealed record TravelGuideBlockInput(Guid GuideId, DateTimeOffset StartsAt, DateTimeOffset EndsAt, string Reason);
public sealed record TravelPaymentReview(string Note, bool IsRefunded, long? ExpectedReceivedAmount = null);
public sealed record DepartureReadinessView(Guid Id, string Title, string Mode, string TimeZone, DateTime StartsAtUtc,
    int Capacity, int ConfirmedGuests, int HeldGuests, string? GuideName, IReadOnlyList<string> Attention);
public sealed record TravelManifestGuest(string Code, string Name, string Phone, int Guests, string? GuideName);
public sealed record TravelManifestView(string Title, string MeetingPoint, DateTime StartsAtUtc, string TimeZone, IReadOnlyList<TravelManifestGuest> Groups);
