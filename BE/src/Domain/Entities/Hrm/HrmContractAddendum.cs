namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmContractAddendum : TenantEntity<Guid>
{
    public HrmContractAddendum() => Id = Guid.NewGuid();

    public Guid ContractId { get; set; }
    public string AddendumNumber { get; set; } = "";
    public DateOnly EffectiveFrom { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal InsuranceSalary { get; set; }
    public string Summary { get; set; } = "";
    public int Revision { get; set; } = 1;
}
