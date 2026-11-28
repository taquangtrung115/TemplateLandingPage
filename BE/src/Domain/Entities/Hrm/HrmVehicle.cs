namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmVehicle : TenantEntity<Guid>
{
    public HrmVehicle() => Id = Guid.NewGuid();

    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int Seats { get; set; }
    public bool IsActive { get; set; } = true;
    public int Revision { get; set; } = 1;
}
