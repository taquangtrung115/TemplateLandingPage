namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmPunch : TenantEntity<Guid>
{
    public HrmPunch() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public Guid BranchId { get; set; }
    public Guid RequestId { get; set; }
    public DateOnly WorkDate { get; set; }
    public DateTime PunchedAtUtc { get; set; }
    public string Direction { get; set; } = "";
    public string Source { get; set; } = "GPS";
    public int? DistanceMeters { get; set; }
    public Guid RecordedByUserId { get; set; }
}
