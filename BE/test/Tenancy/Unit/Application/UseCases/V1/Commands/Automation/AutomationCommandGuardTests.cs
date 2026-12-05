namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Commands.Automation;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Commands.Automation;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Services.V1.Automation;
using System.Globalization;
using Xunit;

public sealed class AutomationCommandGuardTests
{
    [Fact]
    public async Task RunAutomationJobCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new RunAutomationJobCommand("key sample", new DateOnly(2027, 1, 6));
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        var handler = new RunAutomationJobCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAutomationJobCommand_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new UpdateAutomationJobCommand("key sample", 3, true, "local time sample", 6, 7, 8);
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        var handler = new UpdateAutomationJobCommandHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }
}
