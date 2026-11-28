namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmHoliday : TenantEntity<Guid>
{
    public HrmHoliday() => Id = Guid.NewGuid();

    public DateOnly HolidayDate { get; set; }
    public string Name { get; set; } = "";
    public int Revision { get; set; } = 1;
}
