namespace OnePortal.Persistence.Repositories.Travel;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public Task<Result<object>> HoldAsync(HoldBookingInput input, CancellationToken ct)
    {
        if (!input.AcceptedPolicy) return Task.FromResult(Invalid("Vui lòng xác nhận điều kiện đặt tour."));
        if (input.Guests is < 1 or > 50 || !IsToken(input.Token) || !Required(input.Name, 100) ||
            !IsEmail(input.Email) || !Required(input.Phone, 32) || input.Phone.Count(char.IsAsciiDigit) < 7 ||
            input.Phone.Any(character => !char.IsAsciiDigit(character) && character is not ('+' or '-' or ' ' or '(' or ')')))
            return Task.FromResult(Invalid("Vui lòng kiểm tra thông tin liên hệ và số khách."));

        var accessHash = AccessHash(input.Token);
        var requestHash = Hash(JsonSerializer.Serialize(new { input.DepartureId, input.GuideId, input.Guests,
            input.QuotedAmount, input.Name, input.Email, input.Phone }, Json));
        var bookingId = Code("KT-");
        return WriteAsync(async () =>
        {
            var now = Now;
            var prior = await database.TravelBookings.AsNoTracking().SingleOrDefaultAsync(row => row.AccessHash == accessHash, ct);
            if (prior is not null) return prior.RequestHash == requestHash ? Ok(BookingView(prior, now)) : Conflict("Yêu cầu đã được sử dụng.");
            var context = await DepartureAsync(input.DepartureId, ct);
            if (context is null) return Missing();
            var (departure, tour) = context.Value;
            if (await AvailableSeatsAsync(departure, tour.Mode, now, ct) < input.Guests)
                return Conflict("Lịch khởi hành đã hết chỗ. Vui lòng chọn chuyến khác.");
            var requestedGuide = tour.Mode == "Group" ? departure.GuideId : input.GuideId;
            if (requestedGuide is null || (input.GuideId is not null && input.GuideId != requestedGuide))
                return Conflict("Vui lòng xem lại hướng dẫn viên của chuyến.");
            var buffer = await GuideBufferAsync(ct);
            var guide = await FreeGuides(database.TravelGuides.AsNoTracking().Where(row => row.Id == requestedGuide && row.IsActive && Enumerable.Contains(row.TourIds, tour.Id)),
                departure.StartsAtUtc, departure.EndsAtUtc, buffer, departure.Id, now).SingleOrDefaultAsync(ct);
            if (guide is null) return Conflict("Hướng dẫn viên vừa có lịch hoặc đang nghỉ. Vui lòng chọn lại.");
            var amount = tour.Price * input.Guests;
            if (amount != input.QuotedAmount) return Conflict("Giá đã thay đổi. Vui lòng tải lại lịch.");
            var snapshot = new TravelSnapshot(tour.Title, tour.Destination, tour.TimeZone, tour.MeetingPoint, tour.Policy,
                departure.StartsAtUtc, departure.EndsAtUtc, guide.Name, Stops(tour));
            var booking = new TravelBooking
            {
                Code = bookingId, AccessHash = accessHash, RequestHash = requestHash, DepartureId = departure.Id, GuideId = guide.Id,
                Guests = input.Guests, Name = input.Name.Trim(), Email = input.Email, Phone = input.Phone.Trim(), Amount = amount,
                CreatedAtUtc = now, ExpiresAtUtc = new DateTime(Math.Min(now.AddMinutes(HoldMinutes).Ticks, departure.StartsAtUtc.Ticks), DateTimeKind.Utc),
                SnapshotJson = JsonSerializer.Serialize(snapshot, Json),
            };
            database.TravelBookings.Add(booking);
            return Ok(BookingView(booking, now));
        }, ct);
    }

    public async Task<Result<object>> TrackAsync(TravelAccess input, CancellationToken ct)
    {
        if (!ValidAccess(input.Code, input.Token)) return Missing();
        var row = await BookingByAccess(input).AsNoTracking().SingleOrDefaultAsync(ct);
        if (row is null) return Missing();
        var payment = await database.TravelPayments.AsNoTracking().Where(item => item.BookingId == row.Id)
            .Select(item => new { item.Provider, item.Status, IsLocked = item.CheckoutUrl != null || item.LinkId != null
                || item.ReceivedAmount.HasValue || item.Status != TravelStates.Pending }).SingleOrDefaultAsync(ct);
        return Ok(new { booking = BookingView(row, Now), payment, providers = EnabledProviders(row.Amount) });
    }

    public Task<Result<object>> CancelAsync(TravelAccess input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!ValidAccess(input.Code, input.Token)) return Missing();
        var booking = await BookingByAccess(input).SingleOrDefaultAsync(ct);
        if (booking is null) return Missing();
        var now = Now;
        if (booking.Status == TravelStates.Confirmed) return Conflict("Vui lòng gửi yêu cầu hỗ trợ để đổi hoặc hủy tour đã xác nhận.");
        if (BookingStatus(booking, now) == TravelStates.Held)
        {
            var payment = await database.TravelPayments.AsNoTracking().SingleOrDefaultAsync(row => row.BookingId == booking.Id, ct);
            if (payment is not null && IsPaymentLocked(payment))
                return Conflict("Đơn đã mở thanh toán. Hãy chờ hết hạn hoặc liên hệ hỗ trợ.");
            booking.Status = TravelStates.Cancelled;
        }
        return Ok(BookingView(booking, now));
    }, ct);

    private IQueryable<TravelBooking> BookingByAccess(TravelAccess input)
    {
        var hash = AccessHash(input.Token);
        return database.TravelBookings.Where(row => row.Code == input.Code && row.AccessHash == hash);
    }

    private static object BookingView(TravelBooking booking, DateTime now) => new
    {
        booking.Code, booking.Guests, booking.Amount, Status = BookingStatus(booking, now), booking.ExpiresAtUtc,
        Timeline = JsonSerializer.Deserialize<TravelSnapshot>(booking.SnapshotJson, Json),
    };

    private string[] EnabledProviders(long? amount = null) => new[] { "momo", "payos" }
        .Where(provider => gateway.IsEnabled(scope.TenantKey ?? "", provider) && (!amount.HasValue || gateway.SupportsAmount(provider, amount.Value)))
        .ToArray();
}
