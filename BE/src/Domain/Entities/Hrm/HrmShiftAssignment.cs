namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmShiftAssignment : TenantEntity<Guid>
{
    public HrmShiftAssignment() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public Guid ShiftId { get; set; }
    public DateOnly WorkDate { get; set; }
    public int Revision { get; set; } = 1;
}
