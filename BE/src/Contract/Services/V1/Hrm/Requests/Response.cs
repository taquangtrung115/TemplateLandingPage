namespace OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed record RequestView(Guid Id, Guid EmployeeId, string EmployeeName, Guid? VehicleId, string Kind, string Subject, string Note, DateOnly StartDate, DateOnly EndDate, TimeOnly? StartTime, TimeOnly? EndTime, decimal Quantity, string Status, string ReviewNote, DateTime CreatedAtUtc, int Revision, Guid? BenefitPolicyId, string BenefitType, string PayoutMode, decimal? ApprovedAmount, decimal? InsuranceReferenceSalary, int? ChildCount);
public sealed record BenefitPolicyView(Guid Id, string Code, string Name, decimal Amount, string PayoutMode, bool IsTaxExempt, bool IsActive, int Revision);
public sealed record LeaveBalanceView(Guid EmployeeId, int Year, decimal EntitledDays, decimal UsedDays, int Revision);
public sealed record VehicleView(Guid Id, string Code, string Name, int Seats, bool IsActive, int Revision);
