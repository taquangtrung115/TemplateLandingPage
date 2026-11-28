namespace OnePortal.Domain.Entities.Hrm;

using OnePortal.Domain.Abstractions;

public sealed class HrmPayslip : TenantEntity<Guid>
{
    public HrmPayslip() => Id = Guid.NewGuid();

    public Guid PeriodId { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = "";
    public string EmployeeName { get; set; } = "";
    public decimal StandardDays { get; set; }
    public decimal PaidDays { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal OvertimePay { get; set; }
    public decimal OvertimeExempt { get; set; }
    public decimal Gross { get; set; }
    public decimal InsuranceBase { get; set; }
    public decimal EmployeeInsurance { get; set; }
    public decimal EmployeeSocial { get; set; }
    public decimal EmployeeHealth { get; set; }
    public decimal EmployeeUnemployment { get; set; }
    public bool IsInsuranceSuspended { get; set; }
    public decimal WelfarePay { get; set; }
    public decimal EmployerInsurance { get; set; }
    public decimal UnionFee { get; set; }
    public decimal Tax { get; set; }
    public decimal Net { get; set; }
    public decimal EmployerCost { get; set; }
}
