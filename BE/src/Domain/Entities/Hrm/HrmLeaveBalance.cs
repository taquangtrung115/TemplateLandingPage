namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmLeaveBalance : TenantEntity<Guid>
{
    public HrmLeaveBalance() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public int Year { get; set; }
    public decimal EntitledDays { get; set; }
    public decimal UsedDays { get; set; }
    public decimal CompensatoryEntitledDays { get; set; }
    public decimal CompensatoryUsedDays { get; set; }
    public int Revision { get; set; } = 1;
}
