namespace OnePortal.Persistence.Repositories.Travel;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Catalog;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public async Task<Result<object>> SearchAsync(SearchToursQuery filter, CancellationToken ct)
    {
        if (!Fits(filter.Search, 100) || filter.Region is not (null or "domestic" or "international") ||
            filter.Mode is not (null or "Group" or "Private") || filter.Guests is < 1 or > 50 || filter.From > filter.To) return Invalid();
        var now = Now;
        var tours = database.TravelTours.AsNoTracking().Where(row => row.IsPublished);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = SearchPattern(filter.Search.Trim());
            tours = tours.Where(row => EF.Functions.ILike(row.Title, pattern) || EF.Functions.ILike(row.Destination, pattern));
        }
        if (filter.Mode is not null) tours = tours.Where(row => row.Mode == filter.Mode);
        if (filter.Region == "domestic") tours = tours.Where(row => row.Country == "VN");
        if (filter.Region == "international") tours = tours.Where(row => row.Country != "VN");

        if (filter.From.HasValue || filter.To.HasValue || filter.Guests > 1)
        {
            var buffer = await GuideBufferAsync(ct);
            var bookable = SearchableDepartures(filter, now, buffer);
            tours = tours.Where(tour => bookable.Contains(tour.Id));
        }

        var page = Math.Clamp(filter.Page, 1, 1000);
        var size = Math.Clamp(filter.Size, 1, 48);
        var total = await tours.CountAsync(ct);
        var items = await tours.OrderBy(row => row.Title).ThenBy(row => row.Id).Skip((page - 1) * size).Take(size)
            .Select(row => new { row.Id, row.Slug, row.Title, row.Destination, row.Country, row.Summary, row.Mode, row.Days, row.Price, row.ImageUrl }).ToListAsync(ct);
        return Ok(new { items, total, page });
    }

    private IQueryable<Guid> SearchableDepartures(SearchToursQuery filter, DateTime now, int buffer)
    {
        var tenant = database.CurrentTenantId;
        var from = filter.From ?? DateOnly.MinValue;
        var to = filter.To ?? DateOnly.MaxValue;
        // Use one tenant-scoped relation for filtering and paging across candidate departures.
        return database.Database.SqlQuery<Guid>($"""
            SELECT DISTINCT departure."TourId" AS "Value"
            FROM travel."Departures" departure
            JOIN travel."Tours" tour ON tour."TenantId" = departure."TenantId" AND tour."Id" = departure."TourId"
            WHERE departure."TenantId" = {tenant} AND departure."IsOpen"
              AND departure."StartsAtUtc" > {now} AND departure."LocalDate" BETWEEN {from} AND {to}
              AND departure."Capacity" >= {filter.Guests}
              AND (
                (tour."Mode" = 'Group' AND departure."GuideId" IS NOT NULL
                 AND departure."Capacity" - {filter.Guests} >= COALESCE((
                    SELECT SUM(booking."Guests") FROM travel."Bookings" booking
                    WHERE booking."TenantId" = departure."TenantId" AND booking."DepartureId" = departure."Id"
                      AND (booking."Status" = {TravelStates.Confirmed} OR
                           (booking."Status" = {TravelStates.Held} AND booking."ExpiresAtUtc" > {now}))
                 ), 0))
                OR
                (tour."Mode" = 'Private'
                 AND NOT EXISTS (
                    SELECT 1 FROM travel."Bookings" booking
                    WHERE booking."TenantId" = departure."TenantId" AND booking."DepartureId" = departure."Id"
                      AND (booking."Status" = {TravelStates.Confirmed} OR
                           (booking."Status" = {TravelStates.Held} AND booking."ExpiresAtUtc" > {now}))
                 )
                 AND EXISTS (
                    SELECT 1 FROM travel."Guides" guide
                    WHERE guide."TenantId" = departure."TenantId" AND guide."IsActive" AND tour."Id" = ANY(guide."TourIds")
                      AND NOT EXISTS (
                        SELECT 1 FROM travel."Departures" assigned
                        WHERE assigned."TenantId" = guide."TenantId" AND assigned."GuideId" = guide."Id" AND assigned."IsOpen"
                          AND assigned."StartsAtUtc" < departure."EndsAtUtc" + {buffer} * INTERVAL '1 minute'
                          AND assigned."EndsAtUtc" > departure."StartsAtUtc" - {buffer} * INTERVAL '1 minute'
                      )
                      AND NOT EXISTS (
                        SELECT 1 FROM travel."GuideBlocks" block
                        WHERE block."TenantId" = guide."TenantId" AND block."GuideId" = guide."Id"
                          AND block."StartsAtUtc" < departure."EndsAtUtc" AND block."EndsAtUtc" > departure."StartsAtUtc"
                      )
                      AND NOT EXISTS (
                        SELECT 1 FROM travel."Bookings" booking
                        JOIN travel."Departures" assigned
                          ON assigned."TenantId" = booking."TenantId" AND assigned."Id" = booking."DepartureId"
                        WHERE booking."TenantId" = guide."TenantId" AND booking."GuideId" = guide."Id" AND assigned."GuideId" IS NULL
                          AND (booking."Status" = {TravelStates.Confirmed} OR
                               (booking."Status" = {TravelStates.Held} AND booking."ExpiresAtUtc" > {now}))
                          AND assigned."StartsAtUtc" < departure."EndsAtUtc" + {buffer} * INTERVAL '1 minute'
                          AND assigned."EndsAtUtc" > departure."StartsAtUtc" - {buffer} * INTERVAL '1 minute'
                      )
                 ))
              )
            """);
    }

    public async Task<Result<object>> GetTourAsync(string slug, CancellationToken ct)
    {
        if (!ValidSlug(slug)) return Missing();
        var tour = await database.TravelTours.AsNoTracking().SingleOrDefaultAsync(row => row.Slug == slug && row.IsPublished, ct);
        if (tour is null) return Missing();
        var now = Now;
        var active = ActiveBookings(now);
        var departures = await database.TravelDepartures.AsNoTracking()
            .Where(row => row.TourId == tour.Id && row.IsOpen && row.StartsAtUtc > now)
            .OrderBy(row => row.StartsAtUtc).Take(60)
            .Select(row => new { row.Id, row.StartsAtUtc, row.EndsAtUtc, row.LocalDate, row.Capacity, row.GuideId,
                Reserved = active.Where(booking => booking.DepartureId == row.Id).Sum(booking => (int?)booking.Guests) ?? 0 })
            .ToListAsync(ct);
        return Ok(new
        {
            tour.Id, tour.Slug, tour.Title, tour.Destination, tour.Country, tour.TimeZone, tour.Summary, tour.ImageUrl,
            tour.MeetingPoint, tour.Included, tour.Policy, tour.Mode, tour.Days, tour.Price, Itinerary = Stops(tour),
            Departures = departures.Select(row => new { row.Id, row.StartsAtUtc, row.EndsAtUtc, row.LocalDate,
                Seats = tour.Mode == "Private" && row.Reserved > 0 || tour.Mode == "Group" && row.GuideId == null ? 0 : row.Capacity - row.Reserved }),
        });
    }

    public async Task<Result<object>> GetAvailabilityAsync(Guid departureId, int guests, CancellationToken ct)
    {
        if (guests is < 1 or > 50) return Invalid();
        var context = await DepartureAsync(departureId, ct);
        if (context is null) return Missing();
        var (departure, tour) = context.Value;
        var now = Now;
        var seats = await AvailableSeatsAsync(departure, tour.Mode, now, ct);
        if (seats < guests) return Ok(new { seats, guides = Array.Empty<TravelGuideOption>(), amount = tour.Price * guests });
        var guides = await EligibleGuidesAsync(departure, tour, now, ct);
        return Ok(new { seats, guides, amount = tour.Price * guests });
    }

    private async Task<(TravelDeparture Departure, TravelTour Tour)?> DepartureAsync(Guid departureId, CancellationToken ct)
    {
        var row = await (from departure in database.TravelDepartures.AsNoTracking()
            join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
            where departure.Id == departureId && departure.IsOpen && tour.IsPublished
            select new { departure, tour }).SingleOrDefaultAsync(ct);
        return row is null ? null : (row.departure, row.tour);
    }

    private async Task<int> AvailableSeatsAsync(TravelDeparture departure, string mode, DateTime now, CancellationToken ct)
    {
        if (departure.StartsAtUtc <= now || (mode == "Group" && departure.GuideId is null)) return 0;
        var reserved = await ActiveBookings(now).Where(row => row.DepartureId == departure.Id).SumAsync(row => (int?)row.Guests, ct) ?? 0;
        return mode == "Private" && reserved > 0 ? 0 : Math.Max(0, departure.Capacity - reserved);
    }

    private async Task<TravelGuideOption[]> EligibleGuidesAsync(TravelDeparture departure, TravelTour tour, DateTime now, CancellationToken ct)
    {
        // Explicit Enumerable binding avoids the C# span overload in EF expression trees.
        var candidates = database.TravelGuides.AsNoTracking().Where(row => row.IsActive && Enumerable.Contains(row.TourIds, tour.Id));
        if (tour.Mode == "Group") candidates = candidates.Where(row => row.Id == departure.GuideId);
        var buffer = await GuideBufferAsync(ct);
        return await FreeGuides(candidates, departure.StartsAtUtc, departure.EndsAtUtc, buffer, departure.Id, now)
            .OrderBy(row => row.Name).ThenBy(row => row.Id).Take(100)
            .Select(row => new TravelGuideOption(row.Id, row.Name, row.Bio, row.Languages)).ToArrayAsync(ct);
    }

    private IQueryable<TravelGuide> FreeGuides(IQueryable<TravelGuide> guides, DateTime start, DateTime end, int buffer, Guid? excludedDeparture, DateTime now)
    {
        var bufferedStart = start.AddMinutes(-buffer);
        var bufferedEnd = end.AddMinutes(buffer);
        var privateBookings = from booking in ActiveBookings(now)
            join departure in database.TravelDepartures on booking.DepartureId equals departure.Id
            where departure.GuideId == null && departure.Id != excludedDeparture
                && departure.StartsAtUtc < bufferedEnd && departure.EndsAtUtc > bufferedStart
            select booking.GuideId;
        return guides
            .Where(guide => !database.TravelDepartures.Any(row => row.GuideId == guide.Id && row.IsOpen && row.Id != excludedDeparture &&
                row.StartsAtUtc < bufferedEnd && row.EndsAtUtc > bufferedStart))
            .Where(guide => !database.TravelGuideBlocks.Any(row => row.GuideId == guide.Id && row.StartsAtUtc < end && row.EndsAtUtc > start))
            .Where(guide => !privateBookings.Contains(guide.Id));
    }

    private async Task<int> GuideBufferAsync(CancellationToken ct) => await database.TravelSettings.AsNoTracking()
        .Select(row => (int?)row.GuideBufferMinutes).SingleOrDefaultAsync(ct) ?? 60;

    private static TravelStop[] Stops(TravelTour tour) => JsonSerializer.Deserialize<TravelStop[]>(tour.ItineraryJson, Json) ?? [];
}
