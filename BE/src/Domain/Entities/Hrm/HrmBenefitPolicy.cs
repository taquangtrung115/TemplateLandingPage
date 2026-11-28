namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmBenefitPolicy : TenantEntity<Guid>
{
    public HrmBenefitPolicy() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Amount { get; set; }
    public string PayoutMode { get; set; } = "Cash";
    public bool IsTaxExempt { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
