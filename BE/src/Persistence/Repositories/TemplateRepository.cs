namespace OnePortal.Persistence.Repositories;

using OnePortal.Domain.Entities.Categories;
using OnePortal.Domain.Entities.Templates;
using Microsoft.EntityFrameworkCore;
using OnePortal.Domain.Repositories;
using OnePortal.Domain.ReadModels;

public sealed class TemplateRepository : RepositoryBase<Template, Guid>, ITemplateRepository
{
    public TemplateRepository(ApplicationDbContext dbContext)
        : base(dbContext)
    {
    }

    public async Task<Template?> GetBySlugAsync(string slug, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Where(t => !t.IsDeleted && t.Slug == slug.ToLowerInvariant());

        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public Task<Template?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        GetBySlugAsync(slug, true, cancellationToken);

    public async Task<Template?> GetVisibleByIdAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var query = DbSet.AsNoTracking()
            .Where(t => t.Id == id && !t.IsDeleted);

        if (!includeInactive)
        {
            query = query.Where(t => t.IsActive);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public Task<string?> GetNameByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return DbSet.AsNoTracking()
            .Where(template => template.Id == id && !template.IsDeleted)
            .Select(template => template.Name)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        if (DbContext.CurrentTenantId == Guid.Empty || DbContext.CurrentAppKey != "landing") return false;
        var normalized = slug.ToLowerInvariant();
        return await DbSet.IgnoreQueryFilters().AnyAsync(template => template.TenantId == DbContext.CurrentTenantId
            && template.Slug == normalized, cancellationToken);
    }

    public async Task<List<TemplateSummary>> GetListAsync(
        string? category = null,
        Guid? categoryId = null,
        string? badge = null,
        string? search = null,
        bool? isActiveOnly = null,
        bool? isCommunity = null,
        CancellationToken cancellationToken = default,
        int offset = 0,
        int? limit = null)
    {
        IQueryable<Template> query = DbSet.AsNoTracking().Where(t => !t.IsDeleted);

        if (categoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == categoryId.Value);
        }
        else if (!string.IsNullOrWhiteSpace(category) && !category.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var key = category.Trim().ToLowerInvariant();
            query = query.Where(t => t.Category.ToLower() == key
                || DbContext.Categories.Any(c => c.Id == t.CategoryId && c.Slug == key));
        }

        if (!string.IsNullOrWhiteSpace(badge) && !badge.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(t => t.Badge != null && t.Badge.ToLower() == badge.ToLower());
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchLower = search.Trim().ToLower();
            query = query.Where(t => t.Name.ToLower().Contains(searchLower)
                || (t.Description != null && t.Description.ToLower().Contains(searchLower))
                || (t.AuthorName != null && t.AuthorName.ToLower().Contains(searchLower)));
        }

        if (isActiveOnly.HasValue && isActiveOnly.Value)
        {
            query = query.Where(t => t.IsActive);
        }

        if (isCommunity.HasValue)
        {
            query = query.Where(t => t.IsCommunity == isCommunity.Value);
        }

        IQueryable<Template> ordered = query.OrderByDescending(t => t.CreatedAtUtc).ThenBy(t => t.Id);
        if (offset > 0) ordered = ordered.Skip(offset);
        if (limit.HasValue) ordered = ordered.Take(limit.Value);
        return await ordered
            .Select(t => new TemplateSummary(
                t.Id,
                t.Name,
                t.Slug,
                t.Description,
                t.CategoryId,
                t.Category,
                t.ThumbnailUrl,
                t.PreviewUrl,
                t.LongPreviewUrl,
                t.Badge,
                t.AudioUrl,
                t.MusicTitle,
                t.IsActive,
                t.IsCommunity,
                t.AuthorName,
                t.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }
}
