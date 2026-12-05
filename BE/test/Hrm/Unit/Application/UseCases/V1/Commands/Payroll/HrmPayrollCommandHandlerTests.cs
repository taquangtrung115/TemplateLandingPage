namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Payroll;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Payroll;
using OnePortal.Contract.Services.V1.Hrm.Payroll;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmPayrollCommandHandlerTests
{
    [Fact]
    public Task CalculatePayrollCommandPreservesStoreResult()
    {
        var request = new CalculatePayrollCommand(new PayrollInput(Guid.NewGuid(), new DateOnly(2027, 1, 6)));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CalculatePayrollAsync(request.Input, token),
            (target, token) => new CalculatePayrollCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SetPayrollStatusCommandPreservesStoreResult()
    {
        var request = new SetPayrollStatusCommand(Guid.NewGuid(), new PayrollStatusInput("Confirm", 3));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, bool>(
            token => target => target.SetPayrollStatusAsync(request.Id, request.Input, token),
            (target, token) => new SetPayrollStatusCommandHandler(target).Handle(request, token),
            true);
    }
}
