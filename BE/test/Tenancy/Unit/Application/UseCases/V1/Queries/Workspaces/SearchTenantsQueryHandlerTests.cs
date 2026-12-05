namespace OnePortal.Tests.Tenancy.Unit.Application.UseCases.V1.Queries.Workspaces;

using Moq;
using OnePortal.Application.Abstractions;
using OnePortal.Application.Services.Tenancy;
using OnePortal.Application.UseCases.V1.Queries.Tenancy;
using OnePortal.Contract.Services.V1.Tenancy;
using Xunit;

public sealed class SearchTenantsQueryHandlerTests
{
    [Fact]
    public async Task TrimsSearchAndBoundsThePageBeforeReadingWorkspaces()
    {
        using var cancellation = new CancellationTokenSource();
        var actor = new RequestActor();
        actor.Initialize(Guid.NewGuid(), true, null);
        var tenant = new TenantDto(Guid.NewGuid(), "company", "Company", true, []);
        var store = new Mock<ITenantStore>(MockBehavior.Strict);
        store.Setup(x => x.SearchAsync(1, 100, cancellation.Token, "company")).ReturnsAsync([tenant]);

        var result = await new SearchTenantsQueryHandler(store.Object, actor)
            .Handle(new SearchTenantsQuery(-1, 500, " company "), cancellation.Token);

        Assert.Equal(tenant, Assert.Single(result.Value.Items));
    }
}
