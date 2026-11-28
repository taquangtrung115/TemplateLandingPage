namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmDepartment : TenantEntity<Guid>
{
    public HrmDepartment() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid? BranchId { get; set; }
    public Guid? ParentDepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
