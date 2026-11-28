namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmLaborContract : TenantEntity<Guid>
{
    public HrmLaborContract() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public string ContractNumber { get; set; } = "";
    public string ContractType { get; set; } = "";
    public DateOnly SignedDate { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal InsuranceSalary { get; set; }
    public string TaxMethod { get; set; } = "Progressive";
    public string Status { get; set; } = "Active";
    public string Note { get; set; } = "";
    public int Revision { get; set; } = 1;
}
