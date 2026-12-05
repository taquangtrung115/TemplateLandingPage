namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Queries.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Hrm.Payroll;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmPayrollQueryHandlerTests
{
    [Fact]
    public Task EstimatePayQueryPreservesStoreResult()
    {
        var request = new EstimatePayQuery(
            Input: new PayEstimateInput(
                PayDate: new DateOnly(2027, 1, 5),
                BaseSalary: 2.25m,
                InsuranceSalary: 3.25m,
                StandardDays: 4.25m,
                PaidDays: 5.25m,
                Region: 7,
                Dependents: 8,
                TaxMethod: "tax method sample",
                UnpaidDays: 9.25m,
                OvertimeHours: 10.25m,
                OvertimeMultiplier: 11.25m));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, PayEstimateView>(
            token => target => target.EstimatePayAsync(request.Input, token),
            (target, token) => new EstimatePayQueryHandler(target).Handle(request, token),
            new PayEstimateView(
                Gross: 1.25m,
                InsuranceBase: 2.25m,
                EmployeeSocial: 3.25m,
                EmployeeHealth: 4.25m,
                EmployeeUnemployment: 5.25m,
                EmployerInsurance: 6.25m,
                UnionFee: 7.25m,
                OvertimePay: 8.25m,
                OvertimeExempt: 9.25m,
                AssessableIncome: 10.25m,
                Tax: 11.25m,
                Net: 12.25m,
                EmployerCost: 13.25m,
                InsuranceSuspended: true));
    }

    [Fact]
    public Task ListPayrollPeriodsQueryPreservesStoreResult()
    {
        var request = new ListPayrollPeriodsQuery();
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<PayrollPeriodView>>(
            token => target => target.ListPayrollPeriodsAsync(token),
            (target, token) => new ListPayrollPeriodsQueryHandler(target).Handle(request, token),
            []);
    }

    [Fact]
    public Task ListPayslipsQueryPreservesStoreResult()
    {
        var request = new ListPayslipsQuery(Guid.NewGuid(), Guid.NewGuid(), true, 5);
        return HandlerResultAssertions.PreservesAsync<IHrmStore, IReadOnlyList<PayslipView>>(
            token => target => target.ListPayslipsAsync(request.PeriodId, request.Id, request.Self, request.Page, token),
            (target, token) => new ListPayslipsQueryHandler(target).Handle(request, token),
            []);
    }
}
