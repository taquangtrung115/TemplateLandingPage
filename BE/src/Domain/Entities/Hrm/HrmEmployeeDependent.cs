namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmEmployeeDependent : TenantEntity<Guid>
{
    public HrmEmployeeDependent() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public string FullName { get; set; } = "";
    public string Relationship { get; set; } = "";
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsApprovedForTax { get; set; }
}
