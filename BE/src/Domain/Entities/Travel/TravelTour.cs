namespace OnePortal.Domain.Entities.Travel;

using OnePortal.Domain.Abstractions;

public sealed class TravelTour : TenantEntity<Guid>
{
    public TravelTour() => Id = Guid.NewGuid();

    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Destination { get; set; } = "";
    public string Country { get; set; } = "VN";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public string Summary { get; set; } = "";
    public string ImageUrl { get; set; } = "";
    public string MeetingPoint { get; set; } = "";
    public string Included { get; set; } = "";
    public string Policy { get; set; } = "";
    public string Mode { get; set; } = "Group";
    public int Days { get; set; }
    public long Price { get; set; }
    public bool IsPublished { get; set; }
    public string ItineraryJson { get; set; } = "[]";
}
