namespace OnePortal.Persistence.Repositories;

using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.ReadModels;
using OnePortal.Domain.Repositories;
using OnePortal.Persistence.Repositories.Tenancy;

public sealed class AdminOverviewRepository(ApplicationDbContext dbContext) : IAdminOverviewRepository
{
    public async Task<AdminOverviewCounts> GetCountsAsync(CancellationToken cancellationToken = default)
    {
        var templatesCount = await dbContext.Templates.CountAsync(template => !template.IsDeleted, cancellationToken);
        var memberships = dbContext.ApplicationRoles(dbContext.CurrentAppKey, dbContext.CurrentTenantId);
        var usersCount = await dbContext.Users.AsNoTracking().CountAsync(user => user.IsActive
            && memberships.Any(member => member.UserId == user.Id && member.IsActive), cancellationToken);
        var rsvpsCount = await dbContext.RsvpEntries.CountAsync(cancellationToken);
        var guestbookCount = await dbContext.GuestbookEntries.CountAsync(cancellationToken);

        return new AdminOverviewCounts(templatesCount, usersCount, rsvpsCount, guestbookCount);
    }
}
