namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmReviewCycle : TenantEntity<Guid>
{
    public HrmReviewCycle() => Id = Guid.NewGuid();

    public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateOnly DueDate { get; set; }
    public string Status { get; set; } = "Open";
    public string CriteriaJson { get; set; } = "[]";
    public int Revision { get; set; } = 1;
}
