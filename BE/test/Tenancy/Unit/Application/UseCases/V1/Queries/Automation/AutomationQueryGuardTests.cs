namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Queries.Automation;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Automation;
using OnePortal.Application.UseCases.V1.Tenancy.Helpers;
using OnePortal.Contract.Services.V1.Automation;
using Xunit;

public sealed class AutomationQueryGuardTests
{
    [Fact]
    public async Task ListAutomationJobsQuery_WithoutWorkspacePermission()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new ListAutomationJobsQuery();
        var store = new Mock<IAutomationJobStore>(MockBehavior.Strict);
        var handler = new ListAutomationJobsQueryHandler(store.Object, new RequestActor());

        var result = await handler.Handle(request, cancellation.Token);

        Assert.Equal(TenancyErrors.Forbidden, result.Error);
        store.VerifyNoOtherCalls();
    }
}
