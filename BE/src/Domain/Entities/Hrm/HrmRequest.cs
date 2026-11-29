namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmRequest : TenantEntity<Guid>
{
    public HrmRequest() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public Guid? VehicleId { get; set; }
    public Guid? BenefitPolicyId { get; set; }
    public string BenefitType { get; set; } = "";
    public string PayoutMode { get; set; } = "";
    public bool IsTaxExempt { get; set; }
    public decimal? ApprovedAmount { get; set; }
    public decimal? InsuranceReferenceSalary { get; set; }
    public int? ChildCount { get; set; }
    public string Kind { get; set; } = "";
    public string? LeaveType { get; set; }
    public int? LeaveYear { get; set; }
    public Guid? SubmittedByUserId { get; set; }
    public string? ApprovalWorkflowJson { get; set; }
    public int ApprovalStep { get; set; }
    public Guid? PendingApproverUserId { get; set; }
    public DateTime? ApprovalDueAtUtc { get; set; }
    public string Subject { get; set; } = "";
    public string Note { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public decimal Quantity { get; set; }
    public string Status { get; set; } = "Pending";
    public string ReviewNote { get; set; } = "";
    public Guid? ReviewedByUserId { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public int Revision { get; set; } = 1;
}
