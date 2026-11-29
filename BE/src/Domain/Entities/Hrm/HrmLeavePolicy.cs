namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmLeavePolicy : TenantEntity<Guid>
{
    public HrmLeavePolicy() => Id = Guid.NewGuid();
    public int ResetMonth { get; set; } = 1;
    public int ResetDay { get; set; } = 1;
    public decimal AnnualDays { get; set; } = 12;
    public decimal CarryoverLimit { get; set; }
    public bool AllowProxyRequests { get; set; } = true;
    public string ApprovalFlowsJson { get; set; } = "[]";
    public int Revision { get; set; } = 1;
}
