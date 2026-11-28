namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmJobPosting : TenantEntity<Guid>
{
    public HrmJobPosting() => Id = Guid.NewGuid();

    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid DepartmentId { get; set; }
    public Guid BranchId { get; set; }
    public DateOnly? Deadline { get; set; }
    public string Status { get; set; } = "Draft";
    public bool IsDemo { get; set; }
    public int Revision { get; set; } = 1;
}
