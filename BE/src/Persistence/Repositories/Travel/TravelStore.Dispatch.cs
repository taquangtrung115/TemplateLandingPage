namespace OnePortal.Persistence.Repositories.Travel;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Operations;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public async Task<Result<object>> GetDepartureReadinessAsync(int days, int page, CancellationToken ct)
    {
        if (days is < 1 or > 30 || page is < 1 or > 10000) return Invalid("Chọn khoảng từ 1 đến 30 ngày.");

        var now = Now;
        var end = now.AddDays(days);
        var activeBookings = ActiveBookings(now).AsNoTracking();
        var guides = database.TravelGuides.AsNoTracking();
        var upcoming = from departure in database.TravelDepartures.AsNoTracking()
                       join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
                       join guide in guides on departure.GuideId equals (Guid?)guide.Id into groupGuides
                       from guide in groupGuides.DefaultIfEmpty()
                       where departure.IsOpen && departure.StartsAtUtc >= now && departure.StartsAtUtc < end
                       orderby departure.StartsAtUtc, departure.Id
                       select new
                       {
                           departure.Id, tour.Title, tour.Mode, tour.TimeZone, departure.StartsAtUtc, departure.Capacity, tour.IsPublished,
                           GuideName = guide == null ? null : guide.Name,
                           GroupGuideReady = guide != null && guide.IsActive && Enumerable.Contains(guide.TourIds, tour.Id),
                           Confirmed = activeBookings.Where(row => row.DepartureId == departure.Id && row.Status == TravelStates.Confirmed)
                               .Sum(row => (int?)row.Guests) ?? 0,
                           Held = activeBookings.Where(row => row.DepartureId == departure.Id && row.Status == TravelStates.Held)
                               .Sum(row => (int?)row.Guests) ?? 0,
                           PrivateGuideGap = activeBookings.Any(row => row.DepartureId == departure.Id && row.Status == TravelStates.Confirmed &&
                               !guides.Any(assigned => assigned.Id == row.GuideId && assigned.IsActive && Enumerable.Contains(assigned.TourIds, tour.Id))),
                       };
        var rows = await upcoming.Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);
        var items = rows.Take(PageSize).Select(row =>
        {
            var attention = new List<string>(4);
            if (!row.IsPublished) attention.Add("TourUnpublished");
            if ((row.Mode == "Group" && !row.GroupGuideReady) || (row.Mode == "Private" && row.PrivateGuideGap))
                attention.Add("GuideUnavailable");
            if (row.Confirmed == 0 && row.StartsAtUtc <= now.AddHours(48)) attention.Add("NoConfirmedGuests");
            if (row.Held > 0 && row.StartsAtUtc <= now.AddHours(24)) attention.Add("PendingHolds");
            return new DepartureReadinessView(row.Id, row.Title, row.Mode, row.TimeZone, row.StartsAtUtc,
                row.Capacity, row.Confirmed, row.Held, row.GuideName, attention);
        }).ToArray();
        return Ok(new { items, hasMore = page < 10000 && rows.Count > PageSize });
    }

    public async Task<Result<object>> GetManifestAsync(Guid departureId, CancellationToken ct)
    {
        var trip = await (from departure in database.TravelDepartures.AsNoTracking()
                          join tour in database.TravelTours.AsNoTracking() on departure.TourId equals tour.Id
                          where departure.Id == departureId
                          select new { tour.Title, tour.MeetingPoint, departure.StartsAtUtc, tour.TimeZone }).SingleOrDefaultAsync(ct);
        if (trip is null) return Missing();

        var groups = await (from booking in database.TravelBookings.AsNoTracking()
                            join guide in database.TravelGuides.AsNoTracking() on booking.GuideId equals guide.Id into guides
                            from guide in guides.DefaultIfEmpty()
                            where booking.DepartureId == departureId && booking.Status == TravelStates.Confirmed
                            orderby booking.Code, booking.Id
                            select new TravelManifestGuest(booking.Code, booking.Name, booking.Phone, booking.Guests, guide == null ? null : guide.Name))
            .ToListAsync(ct);
        return Ok(new TravelManifestView(trip.Title, trip.MeetingPoint, trip.StartsAtUtc, trip.TimeZone, groups));
    }
}
