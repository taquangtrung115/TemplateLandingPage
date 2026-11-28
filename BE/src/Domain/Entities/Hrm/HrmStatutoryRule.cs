namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmStatutoryRule : TenantEntity<Guid>
{
    public HrmStatutoryRule() => Id = Guid.NewGuid();

    public DateOnly EffectiveFrom { get; set; }
    public string Name { get; set; } = "";
    public decimal ReferenceWage { get; set; }
    public decimal MinWage1 { get; set; }
    public decimal MinWage2 { get; set; }
    public decimal MinWage3 { get; set; }
    public decimal MinWage4 { get; set; }
    public decimal PersonalDeduction { get; set; }
    public decimal DependentDeduction { get; set; }
    public decimal FlatTaxThreshold { get; set; }
    public decimal EmployeeSocialRate { get; set; }
    public decimal EmployeeHealthRate { get; set; }
    public decimal EmployeeUnemploymentRate { get; set; }
    public decimal EmployerSocialRate { get; set; }
    public decimal EmployerHealthRate { get; set; }
    public decimal EmployerUnemploymentRate { get; set; }
    public decimal UnionRate { get; set; }
    public string PitBrackets { get; set; } = "";
    public int Revision { get; set; } = 1;
}
