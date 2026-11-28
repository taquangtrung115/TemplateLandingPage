namespace OnePortal.Persistence.Initialization;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Domain.Entities.Travel;

public sealed class KrungTravelCatalogSeed : ITenantSeedStep
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string AppKey => "travel";
    public string TenantKey => "krung-travel";
    public string Key => "krung-travel-catalog";
    public int Version => 2;

    public async Task ApplyAsync(ApplicationDbContext context, string tenantName, CancellationToken cancellationToken)
    {
        if (await context.TravelTours.AnyAsync(cancellationToken)) return;
        var tours = new[]
        {
            Make("bangkok", "Bangkok bên dòng Chao Phraya", "Bangkok", "TH", "Asia/Bangkok", 2, 3450000, "Group", "Bến tàu Sathon",
                "Dành hai ngày đi phà qua Wat Arun, ghé khu phố cổ và ngắm Bangkok từ mặt sông khi chiều xuống.",
                [new(1, "09:00", "Gặp tại bến Sathon", "Đi thuyền dọc Chao Phraya."), new(1, "14:00", "Wat Arun", "Tham quan chùa và tìm hiểu kiến trúc khảm sứ."),
                 new(2, "09:00", "Phố cổ Rattanakosin", "Thăm khu di tích và dùng bữa trưa địa phương."), new(2, "16:00", "Trở lại bến Sathon", "Kết thúc chuyến tại bến.")]),
            Make("halong", "Hạ Long giữa những vách đá vôi", "Hạ Long", "VN", "Asia/Ho_Chi_Minh", 2, 2950000, "Group", "Cảng Tuần Châu",
                "Lên thuyền ngắm vịnh, chèo kayak ở vùng nước yên và đón bình minh giữa những đảo đá.",
                [new(1, "09:00", "Cảng Tuần Châu", "Gặp hướng dẫn viên và làm thủ tục lên tàu."), new(1, "15:00", "Chèo kayak", "Hoạt động phụ thuộc điều kiện thời tiết."),
                 new(2, "08:00", "Thăm hang động", "Đi bộ theo lối tham quan."), new(2, "14:00", "Về bến", "Xuống tàu tại Tuần Châu.")]),
            Make("hoian", "Hội An qua ngõ nhỏ và đèn lồng", "Hội An", "VN", "Asia/Ho_Chi_Minh", 1, 890000, "Private", "Cổng Chùa Cầu",
                "Đi bộ qua những ngôi nhà cổ, học làm đèn lồng và ghé chợ Hội An.",
                [new(1, "09:00", "Chùa Cầu và phố cổ", "Gặp HDV và đi bộ tham quan di sản."), new(1, "14:00", "Làm đèn lồng", "Tự làm một chiếc đèn cùng nghệ nhân."), new(1, "16:30", "Bờ sông Hoài", "Kết thúc chuyến đi bộ.")]),
            Make("ninhbinh", "Tràng An và những thung lũng đá vôi", "Ninh Bình", "VN", "Asia/Ho_Chi_Minh", 1, 790000, "Private", "Bến thuyền Tràng An",
                "Đi đò qua hang nước Tràng An và dành buổi chiều ngắm đồng lúa từ Hang Múa.",
                [new(1, "09:00", "Đi đò Tràng An", "Tham quan các hang và đền dọc tuyến."), new(1, "14:00", "Hang Múa", "Có thể chọn đi dạo dưới chân núi."), new(1, "17:00", "Về điểm hẹn", "Kết thúc tại bến thuyền.")]),
            Make("sapa", "Hai ngày qua thung lũng Mường Hoa", "Sa Pa", "VN", "Asia/Ho_Chi_Minh", 2, 2250000, "Group", "Quảng trường Sa Pa",
                "Đi bộ qua các bản và ruộng bậc thang, dừng nghỉ và ăn trưa cùng người địa phương.",
                [new(1, "09:00", "Sa Pa", "Tập trung và kiểm tra đồ đi bộ."), new(1, "13:00", "Lao Chải", "Theo đường mòn về bản."),
                 new(2, "09:00", "Tả Van", "Dạo quanh bản và thung lũng."), new(2, "16:00", "Trung tâm Sa Pa", "Về lại quảng trường.")]),
            Make("kyoto", "Kyoto dưới hàng cổng son", "Kyoto", "JP", "Asia/Tokyo", 2, 5800000, "Private", "Ga Kyoto, cổng trung tâm",
                "Khám phá Fushimi Inari, các ngõ nhỏ Higashiyama và khu Gion cùng hướng dẫn viên riêng.",
                [new(1, "09:00", "Fushimi Inari", "Đi bộ qua dãy cổng torii."), new(1, "15:00", "Gion", "Tản bộ qua khu nhà gỗ."),
                 new(2, "09:00", "Higashiyama", "Đi qua những con dốc lát đá."), new(2, "16:00", "Về ga Kyoto", "Kết thúc tại điểm hẹn.")]),
            Make("singapore", "Singapore nhìn từ vịnh Marina", "Singapore", "SG", "Asia/Singapore", 1, 1890000, "Group", "Ga Bayfront, lối B",
                "Theo đường đi bộ ven vịnh, ghé khu vườn nhiệt đới và ngắm đường chân trời khi thành phố lên đèn.",
                [new(1, "09:00", "Ga Bayfront", "Gặp đoàn tại lối B."), new(1, "14:00", "Gardens by the Bay", "Đi bộ qua các khu vườn ven vịnh."), new(1, "18:00", "Marina Bay", "Kết thúc bên bờ vịnh.")]),
            Make("bali", "Bali từ Ubud tới hồ Beratan", "Bali", "ID", "Asia/Makassar", 2, 4100000, "Private", "Trung tâm Ubud",
                "Dành hai ngày cho ruộng lúa, làng nghề và ngôi đền bên hồ trên cao nguyên Bali.",
                [new(1, "09:00", "Ubud", "Gặp hướng dẫn viên và ghé xưởng thủ công."), new(1, "13:30", "Ruộng lúa", "Đi bộ trên đường làng."),
                 new(2, "09:00", "Hồ Beratan", "Thăm khu đền Ulun Danu."), new(2, "17:00", "Về Ubud", "Trả khách tại điểm hẹn.")]),
        };
        var guides = new[]
        {
            Guide("Mai An", "Tiếng Việt, English", tours[1], tours[2], tours[3], tours[4]),
            Guide("Bảo Minh", "Tiếng Việt, English", tours[1], tours[2], tours[3], tours[4]),
            Guide("Narin Suri", "ไทย, English", tours[0]),
            Guide("Aiko Mori", "日本語, English", tours[5]),
            Guide("Jia Tan", "English, 中文", tours[6]),
            Guide("Wayan Arta", "Bahasa Indonesia, English", tours[7]),
        };
        var offsets = new[] { 3, 4, 6, 6, 10, 8, 7, 12 };
        TravelGuide?[] assigned = [guides[2], guides[0], null, null, guides[1], null, guides[4], null];
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var departures = tours.SelectMany((tour, index) => new[] {
            Departure(tour, assigned[index], date.AddDays(offsets[index]), 8),
            Departure(tour, assigned[index], date.AddDays(offsets[index] + 14), index == 1 ? 2 : 8),
        }).ToArray();
        var full = departures[3];
        var now = DateTime.UtcNow;
        var fullTour = tours[1];
        var booking = new TravelBooking
        {
            DepartureId = full.Id, GuideId = guides[0].Id, Code = "KT-DEMO-FULL", AccessHash = Guid.NewGuid().ToString("N"),
            RequestHash = "demo", Name = "Khách minh họa", Email = "booking@example.invalid", Phone = "0000000000",
            Guests = 2, Amount = fullTour.Price * 2, Status = TravelStates.Confirmed, CreatedAtUtc = now, ExpiresAtUtc = now,
            SnapshotJson = JsonSerializer.Serialize(new TravelSnapshot(fullTour.Title, fullTour.Destination, fullTour.TimeZone, fullTour.MeetingPoint,
                fullTour.Policy, full.StartsAtUtc, full.EndsAtUtc, guides[0].Name, JsonSerializer.Deserialize<TravelStop[]>(fullTour.ItineraryJson, Json)!), Json),
        };
        context.TravelTours.AddRange(tours);
        context.TravelGuides.AddRange(guides);
        context.TravelDepartures.AddRange(departures);
        context.TravelBookings.Add(booking);
        context.TravelPayments.Add(new TravelPayment { BookingId = booking.Id, Provider = "payos", OrderNumber = 99999,
            ExpectedAmount = booking.Amount, ReceivedAmount = booking.Amount, Status = TravelStates.Paid, Reference = "DEMO-PAID", ReceivedAtUtc = now });
        context.TravelGuideBlocks.Add(new TravelGuideBlock { GuideId = guides[1].Id, StartsAtUtc = departures[4].StartsAtUtc,
            EndsAtUtc = departures[4].EndsAtUtc, Reason = "Nghỉ phép (minh họa)" });
        context.TravelTickets.Add(new TravelTicket { BookingId = booking.Id, Code = "HT-DEMO-001", AccessHash = Guid.NewGuid().ToString("N"),
            Name = "Khách minh họa", Email = "booking@example.invalid", Message = "Tôi muốn xác nhận giờ có mặt tại cảng.", CreatedAtUtc = now });
    }

    private static TravelTour Make(string slug, string title, string destination, string country, string zone, int days, long price,
        string mode, string meeting, string summary, TravelStop[] stops) => new()
    {
        Slug = slug, Title = title, Destination = destination, Country = country, TimeZone = zone, Days = days, Price = price, Mode = mode,
        MeetingPoint = meeting, Summary = summary, ImageUrl = "/travel/" + slug + ".webp", IsPublished = true,
        Included = days > 1 ? "Hướng dẫn viên, vé tham quan theo lịch và một đêm lưu trú. Vé bay và chi phí cá nhân thanh toán riêng."
            : "Hướng dẫn viên và vé tham quan theo lịch. Di chuyển đến điểm hẹn và chi phí cá nhân thanh toán riêng.",
        Policy = "Vui lòng có mặt sớm 15 phút. Liên hệ hỗ trợ để thay đổi hoặc hủy tour đã xác nhận.",
        ItineraryJson = JsonSerializer.Serialize(stops, Json),
    };

    private static TravelGuide Guide(string name, string languages, params TravelTour[] tours) => new()
    {
        Name = name, Languages = languages, TourIds = tours.Select(tour => tour.Id).ToArray(),
        Bio = "Hướng dẫn viên minh họa cho " + string.Join(", ", tours.Select(tour => tour.Destination)) + ".",
    };

    private static TravelDeparture Departure(TravelTour tour, TravelGuide? guide, DateOnly date, int capacity)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(tour.TimeZone);
        return new TravelDeparture
        {
            TourId = tour.Id, GuideId = guide?.Id, Capacity = capacity, LocalDate = date,
            StartsAtUtc = TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(new TimeOnly(9, 0)), zone),
            EndsAtUtc = TimeZoneInfo.ConvertTimeToUtc(date.AddDays(tour.Days - 1).ToDateTime(new TimeOnly(18, 0)), zone),
        };
    }
}
