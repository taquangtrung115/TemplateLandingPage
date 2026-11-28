namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmAttendancePeriod : TenantEntity<Guid>
{
    public HrmAttendancePeriod() => Id = Guid.NewGuid();

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal StandardDays { get; set; }
    public string Status { get; set; } = "Open";
    public DateTime? LockedAtUtc { get; set; }
    public Guid? LockedByUserId { get; set; }
    public int Revision { get; set; } = 1;
}
