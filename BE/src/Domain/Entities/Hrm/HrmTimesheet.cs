namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmTimesheet : TenantEntity<Guid>
{
    public HrmTimesheet() => Id = Guid.NewGuid();

    public Guid PeriodId { get; set; }
    public Guid EmployeeId { get; set; }
    public decimal PaidDays { get; set; }
    public decimal OvertimeHours { get; set; }
    public decimal UnpaidDays { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
}
