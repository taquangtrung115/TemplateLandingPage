namespace OnePortal.Persistence.Repositories;

using OnePortal.Domain.Entities.Interactions;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Repositories;

public sealed class GuestbookRepository : RepositoryBase<GuestbookEntry, Guid>, IGuestbookRepository
{
    public GuestbookRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<List<GuestbookEntry>> GetByCustomizationIdAsync(Guid customizationId, CancellationToken cancellationToken = default)
    {
        return await DbSet.AsNoTracking().Where(g => g.CustomizationId == customizationId)
            .OrderByDescending(g => g.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<GuestbookEntry> Data, int Total)> GetPageByCustomizationVersionIdAsync(Guid versionId, int page, int pageSize, CancellationToken cancellationToken = default, bool includeHidden = false)
    {
        var query = DbSet.AsNoTracking().Where(entry => entry.CustomizationVersionId == versionId && (includeHidden || !entry.IsHidden));
        var total = await query.CountAsync(cancellationToken);
        var data = await query
            .OrderByDescending(entry => entry.CreatedAtUtc).ThenBy(entry => entry.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (data, total);
    }
}
