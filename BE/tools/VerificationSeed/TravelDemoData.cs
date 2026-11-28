namespace OnePortal.VerificationSeed;

using System.Security.Cryptography;
using System.Text.Json;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Domain.Entities.Travel;
using OnePortal.Persistence;

internal static class TravelDemoData
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly (string Slug, string Destination, string Meeting, string Activity)[] Destinations =
    [
        ("halong", "Hạ Long", "Cảng Tuần Châu", "Đi thuyền qua vịnh và thăm hang đá"),
        ("hoian", "Hội An", "Chùa Cầu", "Làm đèn lồng và đi bộ phố cổ"),
        ("ninhbinh", "Ninh Bình", "Bến Tràng An", "Đi đò qua hang và thung lũng"),
        ("sapa", "Sa Pa", "Quảng trường Sa Pa", "Đi bộ qua thung lũng Mường Hoa"),
    ];
    private static readonly string[] Themes = ["Khám phá địa phương", "Chuyến đi gia đình", "Một ngày chậm", "Sắc màu di sản", "Cuối tuần cùng bạn bè"];

    internal static Task AddAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now.AddHours(7));
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        for (var index = 0; index < DemoDataSeed.MinimumRows; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var number = index + 1;
            var (slug, destination, meeting, activity) = Destinations[index % Destinations.Length];
            var theme = Themes[index / Destinations.Length];
            TravelStop[] stops = [new(1, "09:00", "Gặp hướng dẫn viên", meeting), new(1, "13:30", activity, "Tham quan theo lịch cùng đoàn."), new(1, "16:30", "Kết thúc tại điểm hẹn", "Hướng dẫn viên hỗ trợ hành lý và đưa đoàn về điểm hẹn.")];
            var tour = new TravelTour
            {
                Slug = $"{slug}-demo-{number:00}", Title = $"{destination} · {theme}", Destination = destination,
                Summary = activity + ".", MeetingPoint = meeting, ImageUrl = $"/travel/{slug}.webp", Days = 1, Price = 590_000 + number * 25_000,
                IsPublished = true, Included = "Hướng dẫn viên và vé tham quan", Policy = "Có mặt trước giờ khởi hành 15 phút.",
                ItineraryJson = JsonSerializer.Serialize(stops, Json),
            };
            var guide = new TravelGuide { Name = $"Hướng dẫn viên mẫu {number:00}", Languages = "Tiếng Việt, English", TourIds = [tour.Id], Bio = $"Phụ trách tuyến {destination}." };
            var day = today.AddDays(4 + index);
            var departure = new TravelDeparture { TourId = tour.Id, GuideId = guide.Id, LocalDate = day, Capacity = 16, IsOpen = true,
                StartsAtUtc = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new(9, 0)), zone), EndsAtUtc = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(new(17, 0)), zone) };
            var booking = new TravelBooking { DepartureId = departure.Id, GuideId = guide.Id, Code = $"KT-DEMO-{number:000}",
                AccessHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), RequestHash = $"local-demo-{number:000}",
                Name = $"Khách đặt tour {number:00}", Email = $"tour-{number:00}@example.test", Phone = $"090000{number:0000}",
                Guests = 2, Amount = tour.Price * 2, Status = TravelStates.Confirmed, CreatedAtUtc = now.AddDays(-index), ExpiresAtUtc = now,
                SnapshotJson = JsonSerializer.Serialize(new TravelSnapshot(tour.Title, destination, tour.TimeZone, meeting, tour.Policy,
                    departure.StartsAtUtc, departure.EndsAtUtc, guide.Name, stops), Json) };
            var reference = $"DEMO-TRAVEL-{number:000}";
            var payment = new TravelPayment { BookingId = booking.Id, Provider = "payos", OrderNumber = 99_000 + number,
                ExpectedAmount = booking.Amount, ReceivedAmount = booking.Amount, Status = TravelStates.Paid, Reference = reference, ReceivedAtUtc = booking.CreatedAtUtc };
            context.AddRange(tour, guide, departure, booking, payment,
                new TravelPaymentReceipt { PaymentId = payment.Id, Provider = payment.Provider, Reference = reference, Amount = booking.Amount, ReceivedAtUtc = booking.CreatedAtUtc },
                new TravelGuideBlock { GuideId = guide.Id, StartsAtUtc = departure.StartsAtUtc.AddDays(-1), EndsAtUtc = departure.EndsAtUtc.AddDays(-1), Reason = "Dự phòng lịch điều hành" },
                new TravelTicket { BookingId = booking.Id, Code = $"HT-DEMO-{number:000}", AccessHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)),
                    Name = booking.Name, Email = booking.Email, Message = $"Xin xác nhận điểm hẹn ở {meeting}.", CreatedAtUtc = now.AddDays(-index) });
        }
        return Task.CompletedTask;
    }
}
