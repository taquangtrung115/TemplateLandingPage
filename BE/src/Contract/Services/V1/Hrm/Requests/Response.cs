namespace OnePortal.Contract.Services.V1.Hrm.Requests;

public sealed record RequestView(Guid Id, Guid EmployeeId, string EmployeeName, Guid? VehicleId, string Kind, string Subject, string Note, DateOnly StartDate, DateOnly EndDate, TimeOnly? StartTime, TimeOnly? EndTime, decimal Quantity, string Status, string ReviewNote, DateTime CreatedAtUtc, int Revision, Guid? BenefitPolicyId, string BenefitType, string PayoutMode, decimal? ApprovedAmount, decimal? InsuranceReferenceSalary, int? ChildCount, string? LeaveType = null, Guid? SubmittedByUserId = null, string? ApprovalStage = null, bool WaitingForAssignedApprover = false, IReadOnlyList<ApprovalDecisionView>? ApprovalHistory = null, DateTime? ApprovalDueAtUtc = null, bool ApprovalOverdue = false);
public sealed record BenefitPolicyView(Guid Id, string Code, string Name, decimal Amount, string PayoutMode, bool IsTaxExempt, bool IsActive, int Revision);
public sealed record LeaveBalanceView(Guid EmployeeId, int Year, decimal EntitledDays, decimal UsedDays, int Revision,
    decimal CompensatoryEntitledDays, decimal CompensatoryUsedDays);
public sealed record ApprovalDecisionView(string Stage, string Decision, string? Note, DateTime DecidedAtUtc, Guid? ApproverUserId = null);
public sealed record LeavePolicyView(int ResetMonth, int ResetDay, decimal AnnualDays, decimal CarryoverLimit,
    bool AllowProxyRequests, int Revision, int CurrentLeaveYear, IReadOnlyList<ApprovalFlowInput> ApprovalFlows);
public sealed record VehicleView(Guid Id, string Code, string Name, int Seats, bool IsActive, int Revision);
