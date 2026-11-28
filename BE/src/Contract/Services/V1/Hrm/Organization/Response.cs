namespace OnePortal.Contract.Services.V1.Hrm.Organization;

public sealed record OptionView(Guid Id, string Code, string Name, bool IsActive, int Revision);
public sealed record BranchView(Guid Id, string Code, string Name, bool IsActive, int Revision, string Address, int InsuranceRegion, double? Latitude, double? Longitude, int GeofenceRadiusMeters);
public sealed record DepartmentView(Guid Id, string Code, string Name, bool IsActive, int Revision, Guid? BranchId, Guid? ParentDepartmentId);
public sealed record PositionView(Guid Id, string Code, string Name, bool IsActive, int Revision, Guid? DepartmentId);
public sealed record MemberView(Guid Id, string Email, Guid? EmployeeId = null);
public sealed record OrganizationView(IReadOnlyList<BranchView> Branches, IReadOnlyList<DepartmentView> Departments, IReadOnlyList<PositionView> Positions, IReadOnlyList<MemberView> Members);
public sealed record EmployeeView(Guid Id, Guid? UserId, string EmployeeCode, string FullName, string WorkEmail, string PhoneNumber, DateOnly? DateOfBirth, Guid BranchId, Guid DepartmentId, Guid PositionId, Guid? ManagerId, string Status, DateOnly HireDate, bool IsDemo, int Revision);
public sealed record DependentView(Guid Id, string FullName, string Relationship, DateOnly EffectiveFrom, DateOnly? EffectiveTo, bool IsApprovedForTax);
