namespace OnePortal.Contract.Services.V1.Hrm.Organization;

using OnePortal.Contract.Abstractions.Message;

public sealed record BranchInput(string? Code, string? Name, string? Address, int InsuranceRegion, double? Latitude, double? Longitude, int GeofenceRadiusMeters, bool IsActive, int ExpectedRevision);
public sealed record DepartmentInput(string? Code, string? Name, Guid? BranchId, Guid? ParentDepartmentId, bool IsActive, int ExpectedRevision);
public sealed record PositionInput(string? Code, string? Name, Guid? DepartmentId, bool IsActive, int ExpectedRevision);
public sealed record EmployeeInput(Guid? UserId, string? EmployeeCode, string? FullName, string? WorkEmail, string? PhoneNumber, DateOnly? DateOfBirth, Guid BranchId, Guid DepartmentId, Guid PositionId, Guid? ManagerId, string? Status, DateOnly HireDate, int ExpectedRevision);
public sealed record DependentInput(string? FullName, string? Relationship, DateOnly EffectiveFrom, DateOnly? EffectiveTo, bool IsApprovedForTax);

public sealed record SaveBranchCommand(Guid Id, BranchInput Input) : ICommand<Guid>;
public sealed record SaveDepartmentCommand(Guid Id, DepartmentInput Input) : ICommand<Guid>;
public sealed record SavePositionCommand(Guid Id, PositionInput Input) : ICommand<Guid>;
public sealed record SaveEmployeeCommand(Guid Id, EmployeeInput Input) : ICommand<Guid>;
public sealed record CreateDependentCommand(Guid Id, DependentInput Input) : ICommand<Guid>;
