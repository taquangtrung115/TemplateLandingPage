namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmInsuranceProfile : TenantEntity<Guid>
{
    public HrmInsuranceProfile() => Id = Guid.NewGuid();

    public Guid EmployeeId { get; set; }
    public string SocialInsuranceCode { get; set; } = "";
    public string HealthCardNumber { get; set; } = "";
    public string MedicalFacility { get; set; } = "";
    public string Status { get; set; } = "Participating";
    public int Revision { get; set; } = 1;
}
