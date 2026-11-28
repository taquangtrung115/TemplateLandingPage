namespace OnePortal.Persistence.Repositories.Travel;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Travel.Bookings;
using OnePortal.Contract.Services.V1.Travel.Support;
using OnePortal.Domain.Entities.Travel;

public sealed partial class TravelStore
{
    public async Task<Result<object>> GetSettingsAsync(CancellationToken ct)
    {
        var row = await database.TravelSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        return row is null ? Missing() : Ok(new
        {
            row.Brand, row.ZaloUrl, row.FacebookUrl, row.MessengerUrl, row.Phone, row.Email, row.Hours,
            row.GuideBufferMinutes, Providers = EnabledProviders(),
        });
    }

    public Task<Result<object>> SaveSettingsAsync(TravelSettingsInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Brand, 100) || !IsChannel(input.ZaloUrl, "zalo.me", "oa.zalo.me") ||
            !IsChannel(input.FacebookUrl, "facebook.com", "www.facebook.com") || !IsChannel(input.MessengerUrl, "m.me") ||
            !Fits(input.Phone, 40) || !Fits(input.Hours, 150) || (input.Email is not null && !IsEmail(input.Email)) ||
            input.GuideBufferMinutes is < 0 or > 1440) return Invalid();
        var row = await database.TravelSettings.SingleOrDefaultAsync(ct);
        if (row is null) return Missing();
        if (input.GuideBufferMinutes > row.GuideBufferMinutes)
        {
            var now = Now;
            var group = database.TravelDepartures.AsNoTracking().Where(item => item.GuideId != null && item.IsOpen && item.EndsAtUtc > now)
                .Select(item => new { Guide = item.GuideId!.Value, item.StartsAtUtc, item.EndsAtUtc });
            var privateTours = from booking in ActiveBookings(now).AsNoTracking()
                join departure in database.TravelDepartures.AsNoTracking() on booking.DepartureId equals departure.Id
                where departure.GuideId == null && departure.EndsAtUtc > now
                select new { Guide = booking.GuideId, departure.StartsAtUtc, departure.EndsAtUtc };
            var assignments = group.Concat(privateTours);
            if (await (from earlier in assignments
                       join later in assignments on earlier.Guide equals later.Guide
                       where earlier.StartsAtUtc < later.StartsAtUtc && earlier.EndsAtUtc.AddMinutes(input.GuideBufferMinutes) > later.StartsAtUtc
                       select earlier).AnyAsync(ct))
                return Conflict("Thời gian đệm mới gây trùng lịch hướng dẫn viên.");
        }
        row.Brand = input.Brand.Trim();
        row.ZaloUrl = input.ZaloUrl;
        row.FacebookUrl = input.FacebookUrl;
        row.MessengerUrl = input.MessengerUrl;
        row.Phone = input.Phone;
        row.Email = input.Email;
        row.Hours = input.Hours;
        row.GuideBufferMinutes = input.GuideBufferMinutes;
        return Ok(new { row.Id });
    }, ct);

    public Task<Result<object>> CreateTicketAsync(TravelTicketInput input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (!Required(input.Name, 100) || !IsEmail(input.Email) || !Required(input.Message, 3000) || !IsToken(input.Token)) return Invalid();
        var hash = AccessHash(input.Token);
        var previous = await database.TravelTickets.AsNoTracking().SingleOrDefaultAsync(row => row.AccessHash == hash, ct);
        if (previous is not null) return Ok(new { previous.Code, previous.Status });
        Guid? bookingId = null;
        if (input.Booking is not null)
        {
            if (!ValidAccess(input.Booking.Code, input.Booking.Token)) return Missing();
            bookingId = await BookingByAccess(input.Booking).AsNoTracking().Select(row => (Guid?)row.Id).SingleOrDefaultAsync(ct);
            if (!bookingId.HasValue) return Missing();
        }
        var row = new TravelTicket { BookingId = bookingId, Code = Code("HT-"), AccessHash = hash,
            Name = input.Name.Trim(), Email = input.Email, Message = input.Message.Trim(), CreatedAtUtc = Now };
        database.TravelTickets.Add(row);
        return Ok(new { row.Code, row.Status });
    }, ct);

    public async Task<Result<object>> TrackTicketAsync(TravelAccess input, CancellationToken ct)
    {
        if (!ValidAccess(input.Code, input.Token)) return Missing();
        var hash = AccessHash(input.Token);
        var row = await database.TravelTickets.AsNoTracking().Where(row => row.Code == input.Code && row.AccessHash == hash)
            .Select(row => new { row.Code, row.Status, row.Message, row.Reply, row.CreatedAtUtc }).SingleOrDefaultAsync(ct);
        return row is null ? Missing() : Ok(row);
    }

    public Task<Result<object>> ReplyTicketAsync(Guid id, TravelTicketReply input, CancellationToken ct) => WriteAsync(async () =>
    {
        if (input.Status is not ("Open" or "InProgress" or "Closed") || !Fits(input.Reply, 3000)) return Invalid();
        var row = await database.TravelTickets.FindAsync([id], ct);
        if (row is null) return Missing();
        row.Status = input.Status;
        row.Reply = input.Reply?.Trim();
        return Ok(new { row.Id });
    }, ct);

    private static bool IsChannel(string? value, params string[] hosts) => value is null ||
        Fits(value, 500) && Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == "https" &&
        string.IsNullOrEmpty(uri.UserInfo) && uri.IsDefaultPort && hosts.Contains(uri.Host) && uri.AbsolutePath.Length > 1;
}
