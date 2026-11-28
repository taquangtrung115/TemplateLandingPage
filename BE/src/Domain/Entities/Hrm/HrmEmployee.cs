namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmEmployee : TenantEntity<Guid>
{
    public HrmEmployee() => Id = Guid.NewGuid();

    public Guid? UserId { get; set; }
    public string EmployeeCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string WorkEmail { get; set; } = "";
    public string PhoneNumber { get; set; } = "";
    public DateOnly? DateOfBirth { get; set; }
    public Guid BranchId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid PositionId { get; set; }
    public Guid? ManagerId { get; set; }
    public string Status { get; set; } = "Active";
    public DateOnly HireDate { get; set; }
    public bool IsDemo { get; set; }
    public int Revision { get; set; } = 1;
}
