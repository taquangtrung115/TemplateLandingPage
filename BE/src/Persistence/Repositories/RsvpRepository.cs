namespace OnePortal.Persistence.Repositories;

using OnePortal.Domain.Entities.Interactions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Repositories;

public sealed class RsvpRepository : RepositoryBase<RsvpEntry, Guid>, IRsvpRepository
{
    public RsvpRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<List<RsvpEntry>> GetByCustomizationIdAsync(Guid customizationId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().Where(r => r.CustomizationId == customizationId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<RsvpEntry> Data, int Total)> GetPageByCustomizationVersionIdAsync(Guid versionId, int page, int pageSize,
        CancellationToken cancellationToken = default, string? search = null, bool? checkedIn = null)
    {
        var query = DbSet.AsNoTracking().Where(entry => entry.CustomizationVersionId == versionId);
        if (search is { Length: > 0 })
        {
            var keyword = search.ToLowerInvariant();
            query = query.Where(entry => entry.GuestName.ToLower().Contains(keyword) ||
                entry.Email != null && entry.Email.ToLower().Contains(keyword) ||
                entry.Phone != null && entry.Phone.Contains(keyword));
        }
        if (checkedIn.HasValue)
            query = query.Where(entry => entry.AttendingStatus == "attending" && (entry.CheckedInAtUtc != null) == checkedIn.Value);
        var total = await query.CountAsync(cancellationToken);
        var data = await query
            .OrderByDescending(entry => entry.CreatedAtUtc)
            .ThenBy(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (data, total);
    }

    public async Task<(long ExpectedGuests, long CheckedInGuests)> CountAttendanceAsync(Guid versionId, CancellationToken ct)
    {
        var totals = await DbSet.AsNoTracking().Where(entry => entry.CustomizationVersionId == versionId && entry.AttendingStatus == "attending")
            .GroupBy(_ => 1).Select(group => new
            {
                Expected = group.Sum(entry => (long)entry.NumberOfGuests),
                Arrived = group.Sum(entry => entry.CheckedInAtUtc != null ? (long)entry.NumberOfGuests : 0),
            }).SingleOrDefaultAsync(ct);
        return (totals?.Expected ?? 0, totals?.Arrived ?? 0);
    }

    public Task<RsvpEntry?> FindForArrivalAsync(Guid versionId, Guid entryId, CancellationToken ct) =>
        DbSet.AsNoTracking().SingleOrDefaultAsync(entry => entry.CustomizationVersionId == versionId && entry.Id == entryId, ct);

    public async Task<bool> SetArrivalAsync(Guid versionId, Guid entryId, DateTime? expected, DateTime? arrival, Guid? checkedInBy, CancellationToken ct) =>
        await DbSet.Where(entry => entry.CustomizationVersionId == versionId && entry.Id == entryId
                && entry.AttendingStatus == "attending" && entry.CheckedInAtUtc == expected)
            .ExecuteUpdateAsync(update => update.SetProperty(entry => entry.CheckedInAtUtc, arrival)
                .SetProperty(entry => entry.CheckedInByUserId, checkedInBy), ct) == 1;
}
