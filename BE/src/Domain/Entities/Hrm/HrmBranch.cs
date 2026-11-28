namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmBranch : TenantEntity<Guid>
{
    public HrmBranch() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public int InsuranceRegion { get; set; } = 1;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int GeofenceRadiusMeters { get; set; } = 150;
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
