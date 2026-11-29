namespace OnePortal.Contract.Services.V1.Hrm.Requests;

using OnePortal.Contract.Abstractions.Message;

public sealed record RequestInput(string? Kind, string? Subject, string? Note, DateOnly StartDate, DateOnly EndDate, TimeOnly? StartTime, TimeOnly? EndTime, Guid? VehicleId, decimal Quantity, Guid? BenefitPolicyId = null, string? BenefitType = null, string? LeaveType = null);
public sealed record ReviewRequestInput(string? Decision, string? Note, int ExpectedRevision, decimal? InsuranceReferenceSalary = null, int? ChildCount = null);
public sealed record BenefitPolicyInput(string? Code, string? Name, decimal Amount, string? PayoutMode, bool IsTaxExempt, bool IsActive, int ExpectedRevision);
public sealed record VehicleInput(string? Code, string? Name, int Seats, bool IsActive, int ExpectedRevision);
public sealed record LeaveBalanceInput(int Year, decimal EntitledDays, int ExpectedRevision, decimal? CompensatoryEntitledDays = null);

public sealed record ApprovalStageInput(string? Name, string? Approver, Guid? EmployeeId, int? DueHours = null);
public sealed record ApprovalFlowInput(string? Kind, IReadOnlyList<ApprovalStageInput>? Stages);
public sealed record LeavePolicyInput(int ResetMonth, int ResetDay, decimal AnnualDays, decimal CarryoverLimit,
    bool AllowProxyRequests, int ExpectedRevision, IReadOnlyList<ApprovalFlowInput>? ApprovalFlows = null);
public sealed record SubmitRequestCommand(RequestInput Input, Guid? EmployeeId = null) : ICommand<Guid>;
public sealed record SaveLeavePolicyCommand(LeavePolicyInput Input) : ICommand<bool>;
public sealed record ReviewRequestCommand(Guid Id, ReviewRequestInput Input) : ICommand<bool>;
public sealed record ReviewManagerRequestCommand(Guid Id, ReviewRequestInput Input) : ICommand<bool>;
public sealed record ReassignApprovalInput(Guid EmployeeId, string? Reason, int ExpectedRevision);
public sealed record ReassignApprovalCommand(Guid Id, ReassignApprovalInput Input) : ICommand<bool>;
public sealed record CancelRequestCommand(Guid Id, ReviewRequestInput Input) : ICommand<bool>;
public sealed record SaveVehicleCommand(Guid Id, VehicleInput Input) : ICommand<Guid>;
public sealed record SaveBenefitPolicyCommand(Guid Id, BenefitPolicyInput Input) : ICommand<Guid>;
public sealed record SaveLeaveBalanceCommand(Guid Id, LeaveBalanceInput Input) : ICommand<bool>;
