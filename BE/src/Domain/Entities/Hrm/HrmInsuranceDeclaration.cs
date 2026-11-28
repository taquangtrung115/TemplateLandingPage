namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmInsuranceDeclaration : TenantEntity<Guid>
{
    public HrmInsuranceDeclaration() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public DateOnly EffectiveDate { get; set; }
    public string Action { get; set; } = "";
    public decimal OldSalary { get; set; }
    public decimal NewSalary { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "Draft";
    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public Guid UpdatedByUserId { get; set; }
    public int Revision { get; set; } = 1;
}
