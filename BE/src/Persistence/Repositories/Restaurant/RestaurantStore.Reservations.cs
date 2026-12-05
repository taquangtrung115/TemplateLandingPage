namespace OnePortal.Persistence.Repositories.Restaurant;

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Catalog;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Domain.Entities.Restaurant;

public sealed partial class RestaurantStore
{
    #region Reservation queries
    public async Task<Result<GuestReservationView>> TrackReservationAsync(TrackReservationInput input, CancellationToken ct)
    {
        var code = input.Code?.Trim().ToUpperInvariant();
        if (code is not { Length: 15 } || !IsTrackingKey(input.TrackingKey))
            return Missing<GuestReservationView>();

        var hash = Hash(input.TrackingKey!);
        var reservation = await database.RestaurantReservations.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Code == code && row.TrackingHash == hash, ct);
        return reservation is null ? Missing<GuestReservationView>() : Result.Success(GuestView(reservation));
    }

    public async Task<Result<ReservationPage>> GetReservationsAsync(DateOnly? date, string? status, int page, string? search, CancellationToken ct)
    {
        if (page is < 1 or > 10000 || date is { Year: < 2000 or > 2100 })
            return Invalid<ReservationPage>("Ngày hoặc số trang không hợp lệ.");

        var query = database.RestaurantReservations.AsNoTracking();
        if (date.HasValue)
        {
            var start = LocalMidnightUtc(date.Value);
            query = query.Where(row => row.StartsAtUtc >= start && row.StartsAtUtc < start.AddDays(1));
        }
        if (!string.IsNullOrEmpty(status))
        {
            if (!TryEnum<ReservationStatus>(status, out var state))
                return Invalid<ReservationPage>("Trạng thái đặt bàn không hợp lệ.");
            query = query.Where(row => row.Status == state);
        }
        var keyword = search?.Trim();
        if (!string.IsNullOrEmpty(keyword))
        {
            if (keyword.Length > 100) return Invalid<ReservationPage>("Từ khóa tìm kiếm tối đa 100 ký tự.");
            var pattern = "%" + keyword.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            var phoneDigits = string.Concat(keyword.Where(char.IsAsciiDigit));
            var searchPhone = phoneDigits.Length > 0 && keyword.All(character => char.IsAsciiDigit(character) || "+ .()-".Contains(character));
            query = query.Where(row => EF.Functions.ILike(row.Name, pattern, "\\") || EF.Functions.ILike(row.Code, pattern, "\\")
                || searchPhone && row.Phone.Replace(" ", "").Replace("+", "").Replace(".", "").Replace("(", "").Replace(")", "").Replace("-", "").Contains(phoneDigits));
        }

        var rows = await (from row in query
                          join table in database.RestaurantDiningTables.AsNoTracking() on row.DiningTableId equals (Guid?)table.Id into tables
                          from table in tables.DefaultIfEmpty()
                          orderby row.StartsAtUtc, row.Id
                          select new { Row = row, TableCode = table == null ? null : table.Code })
            .Skip((page - 1) * PageSize).Take(PageSize + 1).ToListAsync(ct);
        return Result.Success(new ReservationPage(rows.Take(PageSize).Select(row => ReservationView(row.Row, row.TableCode)).ToArray(), rows.Count > PageSize));
    }

    public async Task<Result<IReadOnlyList<TableView>>> GetAvailableTablesAsync(Guid id, CancellationToken ct)
    {
        var row = await database.RestaurantReservations.AsNoTracking().SingleOrDefaultAsync(reservation => reservation.Id == id, ct);
        if (row is null) return Missing<IReadOnlyList<TableView>>();

        var overlaps = OverlappingReservations(row.StartsAtUtc, row.EndsAtUtc, row.Id);
        IReadOnlyList<TableView> tables = await database.RestaurantDiningTables.AsNoTracking()
            .Where(table => table.IsActive && table.Seats >= row.Guests && !overlaps.Any(other => other.DiningTableId == table.Id))
            .OrderBy(table => table.Seats).ThenBy(table => table.Code)
            .Select(table => new TableView(table.Id, table.Code, table.Area, table.Seats, table.IsActive)).ToListAsync(ct);
        return Result.Success(tables);
    }
    #endregion

    #region Reservation commands
    public Task<Result<GuestReservationView>> CreateReservationAsync(CreateReservationInput input, CancellationToken ct)
    {
        var phone = input.Phone?.Trim();
        if (input.RequestId == Guid.Empty || !IsTrackingKey(input.TrackingKey) || !Required(input.Name, 100) ||
            phone is null || !Regex.IsMatch(phone, @"^\+?[0-9][0-9 .()-]{7,19}$") ||
            phone.Count(char.IsAsciiDigit) is < 9 or > 15 || !Fits(input.Note, 400) ||
            input.Guests is < 1 or > 100 || input.StartMinute is < 0 or >= 1440 || input.StartMinute % 30 != 0 ||
            input.Date.Year is < 2000 or > 2100)
            return Task.FromResult(Invalid<GuestReservationView>("Kiểm tra tên liên hệ, số điện thoại, ngày giờ và số khách."));

        return WriteAsync(async () =>
        {
            var start = LocalMidnightUtc(input.Date).AddMinutes(input.StartMinute);
            var name = input.Name!.Trim();
            var note = input.Note?.Trim() ?? "";
            var hash = Hash(input.TrackingKey!);
            var existing = await database.RestaurantReservations.AsNoTracking().SingleOrDefaultAsync(row => row.RequestId == input.RequestId, ct);
            if (existing is not null)
                return existing.TrackingHash == hash && existing.StartsAtUtc == start && existing.Name == name &&
                    existing.Phone == phone && existing.Guests == input.Guests && existing.Note == note
                    ? Result.Success(GuestView(existing)) : Conflict<GuestReservationView>("Mã yêu cầu đã được sử dụng.");

            var now = UtcNow;
            if (start <= now || input.Date > DateOnly.FromDateTime(now.Add(LocalOffset)).AddDays(60))
                return Invalid<GuestReservationView>("Chọn một khung giờ trong 60 ngày tới.");

            var profile = await LoadProfileAsync(ct);
            if (profile is null) return Missing<GuestReservationView>();
            if (input.StartMinute < profile.OpensAtMinute || input.StartMinute + profile.BookingMinutes > profile.ClosesAtMinute)
                return Invalid<GuestReservationView>("Khung giờ nằm ngoài giờ nhận đặt bàn.");
            var end = start.AddMinutes(profile.BookingMinutes);
            var overlaps = OverlappingReservations(start, end);
            var suitableTables = database.RestaurantDiningTables.AsNoTracking().Where(table => table.IsActive && table.Seats >= input.Guests);
            if (!await suitableTables.AnyAsync(table => !overlaps.Any(other => other.DiningTableId == table.Id), ct))
                return await suitableTables.AnyAsync(ct)
                    ? Conflict<GuestReservationView>("Khung giờ này đã hết bàn phù hợp. Vui lòng chọn giờ khác.")
                    : Invalid<GuestReservationView>("Quán chưa có bàn phù hợp cho số khách đã chọn.");

            var reservation = new TableReservation
            {
                RequestId = input.RequestId,
                Code = "BN-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6)),
                TrackingHash = hash,
                Name = name,
                Phone = phone,
                Note = note,
                Guests = input.Guests,
                StartsAtUtc = start,
                EndsAtUtc = end,
                CreatedAtUtc = now,
                Status = ReservationStatus.Pending
            };
            database.RestaurantReservations.Add(reservation);
            return Result.Success(GuestView(reservation));
        }, ct);
    }

    public Task<Result<ReservationView>> ChangeReservationAsync(Guid id, ChangeReservationInput input, CancellationToken ct)
    {
        if (!TryEnum<ReservationStatus>(input.Status, out var next) || !TryEnum<ReservationStatus>(input.ExpectedStatus, out var expected))
            return Task.FromResult(Invalid<ReservationView>("Trạng thái đặt bàn chưa hợp lệ."));

        return WriteAsync(async () =>
        {
            var row = await database.RestaurantReservations.SingleOrDefaultAsync(reservation => reservation.Id == id, ct);
            if (row is null) return Missing<ReservationView>();
            var tableId = next == ReservationStatus.Confirmed ? input.DiningTableId : row.DiningTableId;
            var table = tableId.HasValue ? await database.RestaurantDiningTables.AsNoTracking()
                .SingleOrDefaultAsync(candidate => candidate.Id == tableId.Value, ct) : null;

            if (row.Status == next && row.DiningTableId == tableId)
                return Result.Success(ReservationView(row, table?.Code));
            if (row.Status != expected || row.DiningTableId != input.ExpectedDiningTableId || !CanChange(expected, next))
                return Conflict<ReservationView>("Lượt đặt đã thay đổi hoặc không thể chuyển trạng thái này.");

            var now = UtcNow;
            if (next == ReservationStatus.Confirmed)
            {
                if (row.EndsAtUtc <= now) return Conflict<ReservationView>("Khung giờ này đã kết thúc.");
                if (table is null || !table.IsActive || table.Seats < row.Guests)
                    return Invalid<ReservationView>("Chọn bàn đang hoạt động và đủ chỗ.");
                if (await OverlappingReservations(row.StartsAtUtc, row.EndsAtUtc, row.Id).AnyAsync(other => other.DiningTableId == table.Id, ct))
                    return Conflict<ReservationView>("Bàn đã được gán cho một lượt đặt trùng giờ.");
            }
            if (next == ReservationStatus.Seated &&
                (table is null || !table.IsActive ||
                 await database.RestaurantReservations.AsNoTracking().AnyAsync(other =>
                     other.Id != row.Id && other.DiningTableId == table.Id && other.Status == ReservationStatus.Seated, ct)))
                return Conflict<ReservationView>("Bàn hiện chưa sẵn sàng đón khách.");
            if (next == ReservationStatus.Seated && (now < row.StartsAtUtc.AddMinutes(-30) || now >= row.EndsAtUtc))
                return Conflict<ReservationView>("Chỉ có thể nhận khách từ 30 phút trước giờ đặt đến khi kết thúc khung giờ.");
            if (next == ReservationStatus.NoShow && now < row.StartsAtUtc)
                return Conflict<ReservationView>("Chỉ ghi nhận vắng mặt sau giờ đặt.");

            row.DiningTableId = tableId;
            row.Status = next;
            row.UpdatedAtUtc = now;
            row.UpdatedByUserId = actor.UserId;
            return Result.Success(ReservationView(row, table?.Code));
        }, ct);
    }
    #endregion

    #region Reservation rules and projections
    private IQueryable<TableReservation> OverlappingReservations(DateTime start, DateTime end, Guid? excludedId = null) =>
        database.RestaurantReservations.AsNoTracking().Where(row => (!excludedId.HasValue || row.Id != excludedId.Value) &&
            (row.Status == ReservationStatus.Confirmed || row.Status == ReservationStatus.Seated) &&
            row.StartsAtUtc < end && row.EndsAtUtc > start);

    private static bool CanChange(ReservationStatus from, ReservationStatus to) => (from, to) switch
    {
        (ReservationStatus.Pending, ReservationStatus.Confirmed or ReservationStatus.Rejected or ReservationStatus.Cancelled) => true,
        (ReservationStatus.Confirmed, ReservationStatus.Confirmed or ReservationStatus.Seated or ReservationStatus.Cancelled or ReservationStatus.NoShow) => true,
        (ReservationStatus.Seated, ReservationStatus.Completed) => true,
        _ => false
    };

    private static bool IsTrackingKey(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value.ToUpperInvariant())));

    private static GuestReservationView GuestView(TableReservation row) =>
        new(row.Code, row.StartsAtUtc, row.EndsAtUtc, row.Guests, row.Status.ToString());

    private static ReservationView ReservationView(TableReservation row, string? tableCode) =>
        new(row.Id, row.Code, row.Name, row.Phone, row.Note, row.Guests, row.StartsAtUtc, row.EndsAtUtc,
            row.Status.ToString(), row.DiningTableId, tableCode, row.IsWalkIn);
    #endregion
}
