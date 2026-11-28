namespace OnePortal.Contract.Services.V1.Hrm.Payroll;

using OnePortal.Contract.Abstractions.Message;

public sealed record ListPayrollPeriodsQuery() : IQuery<IReadOnlyList<PayrollPeriodView>>;
public sealed record ListPayslipsQuery(Guid? PeriodId, Guid? Id, bool Self, int? Page) : IQuery<IReadOnlyList<PayslipView>>;
public sealed record EstimatePayQuery(PayEstimateInput Input) : IQuery<PayEstimateView>;
