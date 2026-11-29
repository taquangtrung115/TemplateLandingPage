namespace OnePortal.Persistence.Repositories.Tenancy;

using Microsoft.EntityFrameworkCore;
using OnePortal.Contract.Services.V1.Tenancy;
using OnePortal.Domain.Entities.Tenancy;

public sealed partial class TenantStore
{
    public async Task<TenantAuditPage> GetAuditAsync(string? tenantKey, string? action, int page, CancellationToken ct)
    {
        const int pageSize = 25;
        var events = database.TenantAuditEvents.AsNoTracking();
        if (!string.IsNullOrEmpty(tenantKey)) events = events.Where(row => row.TenantKey == tenantKey);
        if (!string.IsNullOrEmpty(action)) events = events.Where(row => row.Action == action);
        var users = database.Users.AsNoTracking();
        var rows = await (from row in events
                          join actorUser in users on row.ActorUserId equals (Guid?)actorUser.Id into actors
                          from actorUser in actors.DefaultIfEmpty()
                          join subject in users on row.SubjectUserId equals (Guid?)subject.Id into subjects
                          from subject in subjects.DefaultIfEmpty()
                          orderby row.OccurredAtUtc descending, row.Id descending
                          select new TenantAuditItem(row.Id, row.TenantKey, row.Action, row.AppKey, row.ActorUserId,
                              actorUser == null ? null : actorUser.FullName, row.SubjectUserId, subject == null ? null : subject.FullName,
                              row.PreviousValue, row.NewValue, row.OccurredAtUtc))
            .Skip((page - 1) * pageSize).Take(pageSize + 1).ToListAsync(ct);
        return new TenantAuditPage(rows.Take(pageSize).ToArray(), page < 10000 && rows.Count > pageSize);
    }

    private void Audit(ApplicationDbContext context, Guid tenantId, string tenantKey, string action,
        string? appKey = null, Guid? subject = null, string? before = null, string? after = null)
    {
        context.TenantAuditEvents.Add(TenantAuditEvent.Record(tenantId, tenantKey, action, actor?.UserId, appKey, subject, before, after));
    }

    private async Task AuditAsync(ApplicationDbContext context, Guid tenantId, string action, CancellationToken ct,
        string? appKey = null, Guid? subject = null, string? before = null, string? after = null)
    {
        var key = await context.Tenants.AsNoTracking().Where(row => row.Id == tenantId).Select(row => row.Key).SingleAsync(ct);
        Audit(context, tenantId, key, action, appKey, subject, before, after);
    }

    private static string AppAccess(bool enabled, bool registration) => (enabled, registration) switch
    {
        (true, true) => "Đã bật · Cho phép tự đăng ký",
        (true, false) => "Đã bật · Tắt tự đăng ký",
        _ => "Đã tắt",
    };

    private static string MemberAccess(string role, bool active) => active ? role : $"{role} · Đã khóa";

    private static string? InheritedAccess(string? role) => role is null ? null : $"Kế thừa từ workspace · {role}";
}
