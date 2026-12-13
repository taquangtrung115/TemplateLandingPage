namespace OnePortal.Domain.Entities.Reelmark;

using OnePortal.Domain.Abstractions;

public sealed class ReelmarkInquiry : TenantEntity<Guid>
{
    public ReelmarkInquiry() => Id = Guid.NewGuid();

    public Guid RequestId { get; set; }
    public string Status { get; set; } = "New";
    public Guid? AssigneeId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public int Revision { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Company { get; set; } = string.Empty;
    public string Need { get; set; } = string.Empty;
    public Guid? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}
