namespace OnePortal.Domain.Repositories;

using OnePortal.Domain.Entities.Templates;
using OnePortal.Domain.Abstractions.Repositories;
using OnePortal.Domain.ReadModels;

public interface ITemplateRepository : IRepositoryBase<Template, Guid>
{
    Task<Template?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<Template?> GetBySlugAsync(string slug, bool includeInactive, CancellationToken cancellationToken = default);
    Task<Template?> GetVisibleByIdAsync(Guid id, bool includeInactive, CancellationToken cancellationToken = default);
    Task<string?> GetNameByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<bool> ExistsBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<List<TemplateSummary>> GetListAsync(
        string? category = null,
        Guid? categoryId = null,
        string? badge = null,
        string? search = null,
        bool? isActiveOnly = null,
        bool? isCommunity = null,
        CancellationToken cancellationToken = default,
        int offset = 0,
        int? limit = null);
}
