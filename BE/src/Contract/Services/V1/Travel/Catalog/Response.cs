namespace OnePortal.Contract.Services.V1.Travel.Catalog;

public sealed record TravelStop(int Day, string Time, string Title, string Description);
public sealed record TourInput(string Slug, string Title, string Destination, string Country, string TimeZone, string Summary,
    string ImageUrl, string MeetingPoint, string Included, string Policy, string Mode, int Days, long Price, bool IsPublished, TravelStop[] Itinerary);
public sealed record TravelGuideOption(Guid Id, string Name, string Bio, string Languages);
public sealed record TravelSnapshot(string Title, string Destination, string TimeZone, string MeetingPoint, string Policy,
    DateTime StartsAtUtc, DateTime EndsAtUtc, string Guide, TravelStop[] Itinerary);
