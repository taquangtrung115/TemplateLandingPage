namespace OnePortal.Contract.Services.V1.Hrm.Payroll;

public sealed record PayrollPeriodView(Guid Id, Guid AttendancePeriodId, Guid StatutoryRuleId, DateOnly PayDate, string Status, int Revision,
    string? ReleaseBlockedReason = null);
public sealed record PayslipView(Guid Id, Guid PeriodId, DateOnly PayDate, string EmployeeCode, string EmployeeName, decimal StandardDays, decimal PaidDays, decimal BaseSalary, decimal OvertimePay, decimal OvertimeExempt, decimal Gross, decimal InsuranceBase, decimal EmployeeInsurance, decimal EmployerInsurance, decimal UnionFee, decimal Tax, decimal Net, decimal EmployerCost, decimal WelfarePay);
public sealed record PayEstimateView(decimal Gross, decimal InsuranceBase, decimal EmployeeSocial, decimal EmployeeHealth, decimal EmployeeUnemployment, decimal EmployerInsurance, decimal UnionFee, decimal OvertimePay, decimal OvertimeExempt, decimal AssessableIncome, decimal Tax, decimal Net, decimal EmployerCost, bool InsuranceSuspended);
