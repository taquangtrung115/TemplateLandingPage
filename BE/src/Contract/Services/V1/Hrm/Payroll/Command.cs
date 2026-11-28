namespace OnePortal.Contract.Services.V1.Hrm.Payroll;

using OnePortal.Contract.Abstractions.Message;

public sealed record PayrollInput(Guid AttendancePeriodId, DateOnly PayDate);
public sealed record PayrollStatusInput(string? Action, int ExpectedRevision);
public sealed record PayEstimateInput(DateOnly PayDate, decimal BaseSalary, decimal InsuranceSalary, decimal StandardDays, decimal PaidDays, int Region, int Dependents, string? TaxMethod, decimal UnpaidDays, decimal OvertimeHours, decimal OvertimeMultiplier);

public sealed record CalculatePayrollCommand(PayrollInput Input) : ICommand<Guid>;
public sealed record SetPayrollStatusCommand(Guid Id, PayrollStatusInput Input) : ICommand<bool>;
