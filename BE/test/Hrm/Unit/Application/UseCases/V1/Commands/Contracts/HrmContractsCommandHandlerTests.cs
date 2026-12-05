namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Contracts;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Contracts;
using OnePortal.Contract.Services.V1.Hrm.Contracts;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmContractsCommandHandlerTests
{
    [Fact]
    public Task CreateAddendumCommandPreservesStoreResult()
    {
        var request = new CreateAddendumCommand(
            Id: Guid.NewGuid(),
            Input: new AddendumInput("addendum number sample", new DateOnly(2027, 1, 6), 3.25m, 4.25m, "summary sample"));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CreateAddendumAsync(request.Id, request.Input, token),
            (target, token) => new CreateAddendumCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveContractCommandPreservesStoreResult()
    {
        var request = new SaveContractCommand(
            Id: Guid.NewGuid(),
            Input: new ContractInput(
                EmployeeId: Guid.NewGuid(),
                ContractNumber: "contract number sample",
                ContractType: "contract type sample",
                SignedDate: new DateOnly(2027, 1, 8),
                EffectiveFrom: new DateOnly(2027, 1, 9),
                EffectiveTo: new DateOnly(2027, 1, 10),
                BaseSalary: 7.25m,
                InsuranceSalary: 8.25m,
                TaxMethod: "tax method sample",
                Status: "Pending",
                Note: "note sample",
                ExpectedRevision: 13));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveContractAsync(request.Id, request.Input, token),
            (target, token) => new SaveContractCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
