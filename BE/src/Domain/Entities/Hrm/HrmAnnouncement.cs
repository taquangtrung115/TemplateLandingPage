namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmAnnouncement : TenantEntity<Guid>
{
    public HrmAnnouncement() => Id = Guid.NewGuid();

    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Category { get; set; } = "General";
    public DateTime PublishedAtUtc { get; set; }
    public bool IsDemo { get; set; }
}
