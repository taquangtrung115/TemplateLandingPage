namespace OnePortal.Persistence.Repositories.Restaurant;

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Abstractions.Shared;
using OnePortal.Contract.Services.V1.Restaurant.Reservations;
using OnePortal.Domain.Entities.Restaurant;

public sealed partial class RestaurantStore
{
    public async Task<Result<FloorView>> GetFloorAsync(CancellationToken ct)
    {
        var profile = await LoadProfileAsync(ct);
        if (profile is null) return Missing<FloorView>();
        var now = UtcNow;
        var midnight = LocalMidnightUtc(DateOnly.FromDateTime(now.Add(LocalOffset)));
        var closesAt = midnight.AddMinutes(profile.ClosesAtMinute);
        var tables = await database.RestaurantDiningTables.AsNoTracking().Where(row => row.IsActive)
            .OrderBy(row => row.Area).ThenBy(row => row.Code).ToListAsync(ct);
        var visits = await database.RestaurantReservations.AsNoTracking()
            .Where(row => row.DiningTableId != null && (row.Status == ReservationStatus.Seated ||
                row.Status == ReservationStatus.Confirmed && row.EndsAtUtc > now && row.StartsAtUtc < closesAt))
            .OrderBy(row => row.StartsAtUtc).ThenBy(row => row.Id).ToListAsync(ct);
        var byTable = visits.ToLookup(row => row.DiningTableId);
        return Result.Success(new FloorView(now, closesAt, now >= midnight.AddMinutes(profile.OpensAtMinute) && now < closesAt,
            tables.Select(table => new FloorTable(table.Id, table.Code, table.Area, table.Seats,
                ToFloorVisit(byTable[table.Id].FirstOrDefault(row => row.Status == ReservationStatus.Seated)),
                ToFloorVisit(byTable[table.Id].FirstOrDefault(row => row.Status == ReservationStatus.Confirmed)))).ToArray()));
    }

    public Task<Result<ReservationView>> SeatWalkInAsync(SeatWalkInInput input, CancellationToken ct)
    {
        if (input.RequestId == Guid.Empty || input.TableId == Guid.Empty || !Fits(input.Name, 100) ||
            input.Guests is < 1 or > 100 || input.Minutes is < 15 or > 180 || input.Minutes % 15 != 0)
            return Task.FromResult(Invalid<ReservationView>("Kiểm tra bàn, số khách và thời lượng theo bước 15 phút."));

        return WriteAsync(async () =>
        {
            var name = string.IsNullOrWhiteSpace(input.Name) ? "Khách vãng lai" : input.Name.Trim();
            var table = await database.RestaurantDiningTables.AsNoTracking().SingleOrDefaultAsync(row => row.Id == input.TableId, ct);
            var existing = await database.RestaurantReservations.SingleOrDefaultAsync(row => row.RequestId == input.RequestId, ct);
            if (existing is not null)
                return existing.IsWalkIn && existing.DiningTableId == input.TableId && existing.Guests == input.Guests &&
                    existing.Name == name && existing.EndsAtUtc == existing.StartsAtUtc.AddMinutes(input.Minutes)
                    ? Result.Success(ReservationView(existing, table?.Code)) : Conflict<ReservationView>("Mã yêu cầu đã được sử dụng.");
            if (table is null || !table.IsActive || table.Seats < input.Guests)
                return Invalid<ReservationView>("Chọn bàn đang hoạt động và đủ chỗ.");

            var profile = await LoadProfileAsync(ct);
            if (profile is null) return Missing<ReservationView>();
            var now = UtcNow;
            var midnight = LocalMidnightUtc(DateOnly.FromDateTime(now.Add(LocalOffset)));
            var end = now.AddMinutes(input.Minutes);
            if (now < midnight.AddMinutes(profile.OpensAtMinute) || end > midnight.AddMinutes(profile.ClosesAtMinute))
                return Conflict<ReservationView>("Thời lượng đón khách phải nằm trong giờ mở cửa.");
            if (await database.RestaurantReservations.AsNoTracking().AnyAsync(row => row.DiningTableId == table.Id &&
                (row.Status == ReservationStatus.Seated || row.Status == ReservationStatus.Confirmed &&
                    row.StartsAtUtc < end && row.EndsAtUtc > now), ct))
                return Conflict<ReservationView>("Bàn đang có khách hoặc có lượt đặt trùng thời gian.");

            var visit = new TableReservation
            {
                RequestId = input.RequestId, Code = "BN-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(6)),
                TrackingHash = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), Name = name, Guests = input.Guests,
                StartsAtUtc = now, EndsAtUtc = end, CreatedAtUtc = now, UpdatedAtUtc = now, UpdatedByUserId = actor.UserId,
                DiningTableId = table.Id, Status = ReservationStatus.Seated, IsWalkIn = true,
            };
            database.RestaurantReservations.Add(visit);
            return Result.Success(ReservationView(visit, table.Code));
        }, ct);
    }

    private static FloorVisit? ToFloorVisit(TableReservation? row) => row is null ? null :
        new(row.Id, row.Name, row.Guests, row.StartsAtUtc, row.EndsAtUtc, row.IsWalkIn);
}
