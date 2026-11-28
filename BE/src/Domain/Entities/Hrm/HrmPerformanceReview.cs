namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmPerformanceReview : TenantEntity<Guid>
{
    public HrmPerformanceReview() => Id = Guid.NewGuid();

    public Guid CycleId { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal? SelfScore { get; set; }
    public decimal? ManagerScore { get; set; }
    public string SelfBreakdownJson { get; set; } = "[]";
    public string ManagerBreakdownJson { get; set; } = "[]";
    public string Feedback { get; set; } = "";
    public string Status { get; set; } = "Open";
    public int Revision { get; set; } = 1;
}
