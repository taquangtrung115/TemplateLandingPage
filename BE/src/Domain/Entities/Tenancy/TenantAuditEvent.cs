namespace OnePortal.Domain.Entities.Tenancy;

using OnePortal.Domain.Abstractions;

public sealed class TenantAuditEvent : GlobalEntity<Guid>
{
    private TenantAuditEvent() { }

    public Guid TenantId { get; private set; }
    public string TenantKey { get; private set; } = "";
    public string Action { get; private set; } = "";
    public string? AppKey { get; private set; }
    public Guid? ActorUserId { get; private set; }
    public Guid? SubjectUserId { get; private set; }
    public string? PreviousValue { get; private set; }
    public string? NewValue { get; private set; }
    public DateTime OccurredAtUtc { get; private set; }

    public static TenantAuditEvent Record(Guid tenantId, string tenantKey, string action, Guid? actorUserId,
        string? appKey, Guid? subjectUserId, string? previousValue, string? newValue) => new()
    {
        Id = Guid.NewGuid(), TenantId = tenantId, TenantKey = tenantKey, Action = action, ActorUserId = actorUserId,
        AppKey = appKey, SubjectUserId = subjectUserId, PreviousValue = previousValue, NewValue = newValue,
        OccurredAtUtc = DateTime.UtcNow,
    };
}
