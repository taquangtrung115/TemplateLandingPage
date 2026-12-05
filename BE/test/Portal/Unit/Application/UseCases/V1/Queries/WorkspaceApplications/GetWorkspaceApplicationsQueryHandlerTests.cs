namespace OnePortal.Tests.Portal.Unit.Application.UseCases.V1.Queries.WorkspaceApplications;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.UseCases.V1.Queries.Tenancy;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class GetWorkspaceApplicationsQueryHandlerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("Company")]
    [InlineData("company/other")]
    public async Task InvalidKeysAreRejectedBeforeReadingTheStore(string key)
    {
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        var handler = new GetWorkspaceApplicationsQueryHandler(store.Object);

        var result = await handler.Handle(new GetWorkspaceApplicationsQuery(key), default);

        Assert.Equal("Tenancy.NotFound", result.Error.Code);
        store.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ActiveWorkspaceWithNoInstalledAppsRemainsDiscoverable()
    {
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        store.Setup(value => value.GetWorkspaceApplicationsAsync("company", default))
            .ReturnsAsync(new WorkspaceApplicationsDto("Company", []));
        var handler = new GetWorkspaceApplicationsQueryHandler(store.Object);

        var result = await handler.Handle(new GetWorkspaceApplicationsQuery("company"), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("Company", result.Value.TenantName);
        Assert.Empty(result.Value.AppKeys);
    }
}
