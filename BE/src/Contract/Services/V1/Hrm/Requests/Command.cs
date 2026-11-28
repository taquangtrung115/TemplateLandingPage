namespace OnePortal.Contract.Services.V1.Hrm.Requests;

using OnePortal.Contract.Abstractions.Message;

public sealed record RequestInput(string? Kind, string? Subject, string? Note, DateOnly StartDate, DateOnly EndDate, TimeOnly? StartTime, TimeOnly? EndTime, Guid? VehicleId, decimal Quantity, Guid? BenefitPolicyId = null, string? BenefitType = null);
public sealed record ReviewRequestInput(string? Decision, string? Note, int ExpectedRevision, decimal? InsuranceReferenceSalary = null, int? ChildCount = null);
public sealed record BenefitPolicyInput(string? Code, string? Name, decimal Amount, string? PayoutMode, bool IsTaxExempt, bool IsActive, int ExpectedRevision);
public sealed record VehicleInput(string? Code, string? Name, int Seats, bool IsActive, int ExpectedRevision);
public sealed record LeaveBalanceInput(int Year, decimal EntitledDays, int ExpectedRevision);

public sealed record SubmitRequestCommand(RequestInput Input) : ICommand<Guid>;
public sealed record ReviewRequestCommand(Guid Id, ReviewRequestInput Input) : ICommand<bool>;
public sealed record CancelRequestCommand(Guid Id, ReviewRequestInput Input) : ICommand<bool>;
public sealed record SaveVehicleCommand(Guid Id, VehicleInput Input) : ICommand<Guid>;
public sealed record SaveBenefitPolicyCommand(Guid Id, BenefitPolicyInput Input) : ICommand<Guid>;
public sealed record SaveLeaveBalanceCommand(Guid Id, LeaveBalanceInput Input) : ICommand<bool>;
