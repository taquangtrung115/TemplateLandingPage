namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmPayrollPeriod : TenantEntity<Guid>
{
    public HrmPayrollPeriod() => Id = Guid.NewGuid();

    public Guid AttendancePeriodId { get; set; }
    public Guid StatutoryRuleId { get; set; }
    public DateOnly PayDate { get; set; }
    public string Status { get; set; } = "Calculated";
    public DateTime? ApprovedAtUtc { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public int Revision { get; set; } = 1;
}
