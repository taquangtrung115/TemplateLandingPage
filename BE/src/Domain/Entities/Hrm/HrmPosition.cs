namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmPosition : TenantEntity<Guid>
{
    public HrmPosition() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
