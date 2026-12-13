namespace OnePortal.Persistence.Repositories.Travel;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public Task<Result<object>> SaveTourAsync(Guid? id, TourInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!ValidSlug(input.Slug) || !Required(input.Title, 160) || !Required(input.Destination, 120) ||
            input.Country is not { Length: 2 } || !input.Country.All(char.IsAsciiLetterUpper) ||
            !Required(input.TimeZone, 80) || !TimeZoneInfo.TryConvertIanaIdToWindowsId(input.TimeZone, out _) ||
            !Required(input.Summary, 1500) || !Required(input.MeetingPoint, 500) || !Required(input.Policy, 2000) ||
            !Fits(input.Included, 2000) || !ValidImage(input.ImageUrl) || input.Mode is not ("Group" or "Private") ||
            input.Days is < 1 or > 30 || input.Price is < 1000 or > 100_000_000 ||
            input.Itinerary is not { Length: >= 1 and <= 150 } || input.Itinerary.Any(stop => stop is null || stop.Day < 1 ||
                stop.Day > input.Days || !TimeOnly.TryParseExact(stop.Time, "HH:mm", out _) ||
                !Required(stop.Title, 200) || !Fits(stop.Description, 600)) || input.Itinerary.Select(stop => stop.Day).Distinct().Count() != input.Days)
            return Invalid("Kiểm tra thông tin tour, múi giờ và lịch trình của từng ngày.");

        var tour = id.HasValue ? await database.TravelTours.FindAsync([id.Value], ct) : new TravelTour();
        if (tour is null) return Missing();
        if (await database.TravelTours.AnyAsync(row => row.Slug == input.Slug && row.Id != tour.Id, ct))
            return Conflict("Đường dẫn tour đã tồn tại.");
        var stops = input.Itinerary.OrderBy(stop => stop.Day).ThenBy(stop => stop.Time).ToArray();
        if (id.HasValue)
        {
            var departures = database.TravelDepartures.AsNoTracking().Where(row => row.TourId == tour.Id);
            if (tour.Mode != input.Mode || tour.TimeZone != input.TimeZone || tour.Days != input.Days)
            {
                if (await departures.AnyAsync(ct))
                    return Conflict("Hãy tạo tour mới khi cần đổi loại, múi giờ hoặc số ngày của tour đã có lịch.");
            }
            else if (!Stops(tour).SequenceEqual(stops))
            {
                var now = Now;
                var zone = TimeZoneInfo.FindSystemTimeZoneById(input.TimeZone);
                var activeDepartures = departures.Where(row => row.IsOpen && row.StartsAtUtc > now)
                    .Select(row => new { row.StartsAtUtc, row.EndsAtUtc }).AsAsyncEnumerable();
                await foreach (var departure in activeDepartures.WithCancellation(ct))
                    if (!FitsDeparture(stops, departure.StartsAtUtc, departure.EndsAtUtc, zone))
                        return Conflict("Lịch trình có hoạt động ngoài giờ của một chuyến đang mở.");
            }
        }

        tour.Slug = input.Slug;
        tour.Title = input.Title.Trim();
        tour.Destination = input.Destination.Trim();
        tour.Country = input.Country;
        tour.TimeZone = input.TimeZone;
        tour.Summary = input.Summary.Trim();
        tour.ImageUrl = input.ImageUrl ?? "";
        tour.MeetingPoint = input.MeetingPoint.Trim();
        tour.Included = input.Included?.Trim() ?? "";
        tour.Policy = input.Policy.Trim();
        tour.Mode = input.Mode;
        tour.Days = input.Days;
        tour.Price = input.Price;
        tour.ItineraryJson = JsonSerializer.Serialize(stops, Json);
        tour.IsPublished = input.IsPublished;
        if (id is null) database.TravelTours.Add(tour);
        return Ok(new { tour.Id });
    }, ct);

    public Task<Result<object>> SaveGuideAsync(Guid? id, TravelGuideInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Name, 100) || !Required(input.Languages, 150) || !Fits(input.Bio, 1500) ||
            input.TourIds is not { Length: <= 250 }) return Invalid();
        var tourIds = input.TourIds.Distinct().ToArray();
        if (await database.TravelTours.CountAsync(row => Enumerable.Contains(tourIds, row.Id), ct) != tourIds.Length) return Invalid();
        var guide = id.HasValue ? await database.TravelGuides.FindAsync([id.Value], ct) : new TravelGuide();
        if (guide is null) return Missing();
        var now = Now;
        if (id.HasValue)
        {
            var assigned = database.TravelDepartures.Where(row => row.GuideId == guide.Id && row.IsOpen && row.EndsAtUtc > now)
                .Select(row => row.TourId);
            var booked = from booking in ActiveBookings(now)
                join departure in database.TravelDepartures on booking.DepartureId equals departure.Id
                where booking.GuideId == guide.Id && departure.EndsAtUtc > now
                select departure.TourId;
            if (await assigned.Union(booked).AnyAsync(tourId => !input.IsActive || !Enumerable.Contains(tourIds, tourId), ct))
                return Conflict("Hướng dẫn viên còn chuyến hoặc booking đang hiệu lực.");
        }
        guide.Name = input.Name.Trim();
        guide.Bio = input.Bio?.Trim() ?? "";
        guide.Languages = input.Languages.Trim();
        guide.TourIds = tourIds;
        guide.IsActive = input.IsActive;
        if (id is null) database.TravelGuides.Add(guide);
        return Ok(new { guide.Id });
    }, ct);

    public Task<Result<object>> SaveDepartureAsync(Guid? id, TravelDepartureInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var now = Now;
        var startsAt = input.StartsAt.UtcDateTime;
        var endsAt = input.EndsAt.UtcDateTime;
        if (startsAt <= now || endsAt <= startsAt || input.Capacity is < 1 or > 200) return Invalid();
        var tour = await database.TravelTours.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.TourId, ct);
        if (tour is null) return Missing();
        var zone = TimeZoneInfo.FindSystemTimeZoneById(tour.TimeZone);
        var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(startsAt, zone));
        var localEnd = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(endsAt, zone));
        if (localEnd.DayNumber - localDate.DayNumber != tour.Days - 1 || !FitsDeparture(Stops(tour), startsAt, endsAt, zone) ||
            (tour.Mode == "Group" && input.IsOpen && input.GuideId is null) || (tour.Mode == "Private" && input.GuideId is not null))
            return Invalid("Kiểm tra số ngày, giờ hoạt động và hướng dẫn viên của chuyến.");

        var departure = id.HasValue ? await database.TravelDepartures.FindAsync([id.Value], ct) : new TravelDeparture();
        if (departure is null) return Missing();
        if (id.HasValue && departure.TourId != input.TourId) return Conflict("Không thể đổi tour của chuyến đã tạo.");
        var seats = id.HasValue ? await ActiveBookings(now).Where(row => row.DepartureId == departure.Id).SumAsync(row => (int?)row.Guests, ct) ?? 0 : 0;
        if (seats > 0 && (!input.IsOpen || input.Capacity < seats || startsAt != departure.StartsAtUtc ||
            endsAt != departure.EndsAtUtc || input.GuideId != departure.GuideId))
            return Conflict("Chuyến có khách đang giữ chỗ hoặc đã xác nhận.");
        if (input.GuideId is Guid guideId)
        {
            var qualified = database.TravelGuides.AsNoTracking().Where(row => row.Id == guideId && row.IsActive && Enumerable.Contains(row.TourIds, tour.Id));
            if (input.IsOpen) qualified = FreeGuides(qualified, startsAt, endsAt, await GuideBufferAsync(ct), departure.Id, now);
            if (!await qualified.AnyAsync(ct)) return Conflict("Hướng dẫn viên chưa đủ điều kiện hoặc trùng lịch.");
        }
        departure.TourId = tour.Id;
        departure.GuideId = input.GuideId;
        departure.StartsAtUtc = startsAt;
        departure.EndsAtUtc = endsAt;
        departure.LocalDate = localDate;
        departure.Capacity = input.Capacity;
        departure.IsOpen = input.IsOpen;
        if (id is null) database.TravelDepartures.Add(departure);
        return Ok(new { departure.Id });
    }, ct);

    public Task<Result<object>> SaveBlockAsync(TravelGuideBlockInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        var now = Now;
        var start = input.StartsAt.UtcDateTime;
        var end = input.EndsAt.UtcDateTime;
        if (start >= end || end <= now || !Required(input.Reason, 350)) return Invalid();
        var guide = database.TravelGuides.AsNoTracking().Where(row => row.Id == input.GuideId);
        if (!await FreeGuides(guide, start, end, 0, null, now).AnyAsync(ct))
            return Conflict("Khoảng nghỉ trùng lịch đã phân hoặc khoảng nghỉ khác.");
        var block = new TravelGuideBlock { GuideId = input.GuideId, StartsAtUtc = start, EndsAtUtc = end, Reason = input.Reason.Trim() };
        database.TravelGuideBlocks.Add(block);
        return Ok(new { block.Id });
    }, ct);

    public Task<Result<object>> RemoveBlockAsync(Guid id, CancellationToken ct) => WriteAsync(async () =>
    {
        var row = await database.TravelGuideBlocks.FindAsync([id], ct);
        if (row is null) return Missing();
        database.TravelGuideBlocks.Remove(row);
        return Ok(new { row.Id });
    }, ct);

    public Task<Result<object>> GetOperationsAsync(string section, int page, bool includePageInfo, CancellationToken ct)
    {
        const int maxPage = 10000;
        var currentPage = Math.Clamp(page, 1, maxPage);
        var offset = (currentPage - 1) * PageSize;
        var now = Now;

        async Task<Result<object>> ReadPageAsync<T>(IQueryable<T> query, Func<T, object>? project = null)
        {
            var limit = includePageInfo && currentPage < maxPage ? PageSize + 1 : PageSize;
            var rows = await query.Skip(offset).Take(limit).ToListAsync(ct);
            var hasMore = rows.Count > PageSize;
            if (hasMore) rows.RemoveAt(PageSize);
            object items = project is null ? rows : rows.Select(project).ToArray();
            return Ok(includePageInfo ? new { items, hasMore } : items);
        }

        switch (section)
        {
            case "tours":
                return ReadPageAsync(database.TravelTours.AsNoTracking().OrderBy(row => row.Title).ThenBy(row => row.Id),
                    tour => new { tour.Id, tour.Slug, tour.Title, tour.Destination, tour.Country,
                        tour.TimeZone, tour.Summary, tour.ImageUrl, tour.MeetingPoint, tour.Included, tour.Policy, tour.Mode,
                        tour.Days, tour.Price, tour.IsPublished, Itinerary = Stops(tour) });
            case "guides":
                return ReadPageAsync(database.TravelGuides.AsNoTracking().OrderBy(row => row.Name).ThenBy(row => row.Id)
                    .Select(row => new { row.Id, row.Name, row.Bio, row.Languages, row.TourIds, row.IsActive }));
            case "departures":
                return ReadPageAsync(from departure in database.TravelDepartures.AsNoTracking()
                    join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
                    orderby departure.StartsAtUtc descending, departure.Id
                    select new { departure.Id, departure.TourId, departure.GuideId, departure.StartsAtUtc, departure.EndsAtUtc,
                        departure.Capacity, departure.IsOpen, tour.TimeZone, tour.Title });
            case "bookings":
                return ReadPageAsync(database.TravelBookings.AsNoTracking().OrderByDescending(row => row.CreatedAtUtc).ThenBy(row => row.Id),
                    row => new { row.Id, row.Name, row.Email, row.Phone, row.CancellationFee, row.CancellationReason, row.CancelledAtUtc, Details = BookingView(row, now) });
            case "payments":
                return ReadPageAsync(from payment in database.TravelPayments.AsNoTracking()
                    join booking in database.TravelBookings.AsNoTracking() on payment.BookingId equals booking.Id
                    orderby payment.Status == TravelStates.NeedsReview descending, booking.CreatedAtUtc descending, payment.Id
                    select new { payment.Id, booking.Code, payment.Provider, payment.ExpectedAmount, payment.ReceivedAmount, payment.Status,
                        booking.CancellationFee, booking.CancelledAtUtc, payment.RefundedAmount, payment.Reference, payment.OrderNumber, payment.ReceivedAtUtc, payment.ReviewNote });
            case "tickets":
                return ReadPageAsync(from ticket in database.TravelTickets.AsNoTracking()
                    join booking in database.TravelBookings.AsNoTracking() on ticket.BookingId equals booking.Id into bookingMatch
                    from booking in bookingMatch.DefaultIfEmpty()
                    orderby ticket.Status == "Open" descending, ticket.CreatedAtUtc descending, ticket.Id
                    select new { ticket.Id, ticket.Code, ticket.Name, ticket.Email, ticket.Message, ticket.Status, ticket.Reply,
                        ticket.CreatedAtUtc, BookingCode = booking == null ? null : booking.Code });
            default:
                return Task.FromResult(Missing());
        }
    }

    public async Task<Result<object>> GetScheduleAsync(Guid guideId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct)
    {
        if (from >= to || to - from > TimeSpan.FromDays(93)) return Invalid();
        if (!await database.TravelGuides.AsNoTracking().AnyAsync(row => row.Id == guideId, ct)) return Missing();
        var start = from.UtcDateTime;
        var end = to.UtcDateTime;
        var now = Now;
        var group = from departure in database.TravelDepartures.AsNoTracking()
            join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
            where departure.GuideId == guideId && departure.IsOpen && departure.StartsAtUtc < end && departure.EndsAtUtc > start
            select new { departure.Id, departure.StartsAtUtc, departure.EndsAtUtc, Kind = "Group", Title = tour.Title };
        var privateTours = from booking in ActiveBookings(now).AsNoTracking()
            join departure in database.TravelDepartures.AsNoTracking() on booking.DepartureId equals departure.Id
            join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
            where booking.GuideId == guideId && departure.GuideId == null && departure.StartsAtUtc < end && departure.EndsAtUtc > start
            select new { booking.Id, departure.StartsAtUtc, departure.EndsAtUtc, Kind = booking.Status, Title = tour.Title };
        var blocks = database.TravelGuideBlocks.AsNoTracking().Where(row => row.GuideId == guideId && row.StartsAtUtc < end && row.EndsAtUtc > start)
            .Select(row => new { row.Id, row.StartsAtUtc, row.EndsAtUtc, Kind = "Unavailable", Title = row.Reason });
        return Ok(await group.Concat(privateTours).Concat(blocks).OrderBy(row => row.StartsAtUtc).ThenBy(row => row.Id).ToListAsync(ct));
    }

    private static bool ValidImage(string? value) => string.IsNullOrEmpty(value) ||
        Fits(value, 500) && (System.Text.RegularExpressions.Regex.IsMatch(value, "^/travel/[a-z0-9-]+\\.webp$") ||
            Uri.TryCreate(value, UriKind.Absolute, out var url) && url.Scheme == "https" && string.IsNullOrEmpty(url.UserInfo));

    private static bool FitsDeparture(TravelStop[] stops, DateTime startsAt, DateTime endsAt, TimeZoneInfo zone)
    {
        if (stops.Length == 0) return false;
        var localStart = TimeZoneInfo.ConvertTimeFromUtc(startsAt, zone);
        var startDate = DateOnly.FromDateTime(localStart);
        foreach (var stop in stops)
        {
            var localStop = startDate.AddDays(stop.Day - 1).ToDateTime(TimeOnly.ParseExact(stop.Time, "HH:mm", System.Globalization.CultureInfo.InvariantCulture));
            if (zone.IsInvalidTime(localStop) || zone.IsAmbiguousTime(localStop)) return false;
            var instant = TimeZoneInfo.ConvertTimeToUtc(localStop, zone);
            if (instant < startsAt || instant > endsAt) return false;
        }
        return true;
    }
}
