namespace OnePortal.Tests.Hrm.Unit.Application.UseCases.V1.Commands.Organization;

using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Commands.Hrm.Organization;
using OnePortal.Contract.Services.V1.Hrm.Organization;
using OnePortal.Testing.Unit;
using Xunit;

public sealed class HrmOrganizationCommandHandlerTests
{
    [Fact]
    public Task CreateDependentCommandPreservesStoreResult()
    {
        var request = new CreateDependentCommand(
            Id: Guid.NewGuid(),
            Input: new DependentInput(
                FullName: "full name sample",
                Relationship: "relationship sample",
                EffectiveFrom: new DateOnly(2027, 1, 7),
                EffectiveTo: new DateOnly(2027, 1, 8),
                IsApprovedForTax: true));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.CreateDependentAsync(request.Id, request.Input, token),
            (target, token) => new CreateDependentCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveBranchCommandPreservesStoreResult()
    {
        var request = new SaveBranchCommand(
            Id: Guid.NewGuid(),
            Input: new BranchInput("TEST-001", "Sample record", "address sample", 5, 5.5, 6.5, 8, true, 10));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveBranchAsync(request.Id, request.Input, token),
            (target, token) => new SaveBranchCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveDepartmentCommandPreservesStoreResult()
    {
        var request = new SaveDepartmentCommand(
            Id: Guid.NewGuid(),
            Input: new DepartmentInput("TEST-001", "Sample record", Guid.NewGuid(), Guid.NewGuid(), true, 7));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveDepartmentAsync(request.Id, request.Input, token),
            (target, token) => new SaveDepartmentCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SaveEmployeeCommandPreservesStoreResult()
    {
        var request = new SaveEmployeeCommand(
            Id: Guid.NewGuid(),
            Input: new EmployeeInput(
                UserId: Guid.NewGuid(),
                EmployeeCode: "employee code sample",
                FullName: "full name sample",
                WorkEmail: "work email sample",
                PhoneNumber: "phone number sample",
                DateOfBirth: new DateOnly(2027, 1, 10),
                BranchId: Guid.NewGuid(),
                DepartmentId: Guid.NewGuid(),
                PositionId: Guid.NewGuid(),
                ManagerId: Guid.NewGuid(),
                Status: "Pending",
                HireDate: new DateOnly(2027, 1, 16),
                ExpectedRevision: 14));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SaveEmployeeAsync(request.Id, request.Input, token),
            (target, token) => new SaveEmployeeCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }

    [Fact]
    public Task SavePositionCommandPreservesStoreResult()
    {
        var request = new SavePositionCommand(
            Id: Guid.NewGuid(),
            Input: new PositionInput("TEST-001", "Sample record", Guid.NewGuid(), true, 6));
        return HandlerResultAssertions.PreservesAsync<IHrmStore, Guid>(
            token => target => target.SavePositionAsync(request.Id, request.Input, token),
            (target, token) => new SavePositionCommandHandler(target).Handle(request, token),
            Guid.NewGuid());
    }
}
